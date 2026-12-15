// Recordatorios desde el service worker (lo importan service-worker.js y service-worker.published.js).
// Repite la comprobación de ReminderService (Numa.Core) leyendo IndexedDB directamente, para avisar aunque la app
// esté cerrada donde el navegador ofrece Periodic Background Sync. Las claves y el texto deben coincidir con los de .NET.

const REMINDER_TAG = "numa-reminders";
const ENABLED_KEY = "notifications.enabled";
const LAST_NOTIFIED_KEY = "notifications.lastUpcoming";
const MAX_LINES = 4;

self.addEventListener("periodicsync", event => {
    if (event.tag === REMINDER_TAG) event.waitUntil(checkReminders().catch(() => { }));
});

// Al tocar la notificación se enfoca la app si está abierta o se abre.
self.addEventListener("notificationclick", event => {
    event.notification.close();
    const appUrl = new URL("./", self.location).href;
    event.waitUntil((async () => {
        const windows = await self.clients.matchAll({ type: "window", includeUncontrolled: true });
        const existing = windows.find(w => w.url.startsWith(appUrl));
        if (existing) return existing.focus();
        return self.clients.openWindow(appUrl);
    })());
});

async function checkReminders() {
    const db = await openDb();
    if (!db) return;
    try {
        const enabled = (await get(db, "settings", ENABLED_KEY))?.value === "1";
        const today = dateKey(new Date());
        if (!enabled || (await get(db, "settings", LAST_NOTIFIED_KEY))?.value === today) return;

        const tomorrowDate = new Date();
        tomorrowDate.setDate(tomorrowDate.getDate() + 1);
        const tomorrow = dateKey(tomorrowDate);

        const due = (await getAll(db, "recurringExpenses"))
            .filter(r => r.active && r.amount > 0 && r.nextDate === tomorrow)
            .sort((a, b) => b.amount - a.amount);
        if (due.length === 0) return;

        const categories = new Map((await getAll(db, "categories")).map(c => [c.id, c.name]));
        const money = new Intl.NumberFormat("es-ES", { style: "currency", currency: "EUR" });
        const lines = due.slice(0, MAX_LINES).map(r => `${r.note || categories.get(r.categoryId) || "Gasto recurrente"} · ${money.format(r.amount)}`);
        if (due.length > MAX_LINES) lines.push(`y ${due.length - MAX_LINES} más`);
        const title = due.length === 1 ? "Mañana se cobra un gasto recurrente" : `Mañana se cobran ${due.length} gastos recurrentes`;

        await self.registration.showNotification(title, {
            body: lines.join("\n"), tag: REMINDER_TAG, icon: "icon-192.png", badge: "icon-192.png",
        });
        await put(db, "settings", { key: LAST_NOTIFIED_KEY, value: today });
    } finally {
        db.close();
    }
}

function dateKey(date) {
    const pad = n => String(n).padStart(2, "0");
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

// Abre la base de datos en su versión actual sin crearla ni actualizarla (eso lo hace la app).
function openDb() {
    return new Promise(resolve => {
        const request = indexedDB.open("numa");
        request.onupgradeneeded = () => request.transaction.abort();
        request.onsuccess = () => {
            const db = request.result;
            const ready = ["settings", "recurringExpenses", "categories"].every(s => db.objectStoreNames.contains(s));
            if (!ready) { db.close(); resolve(null); } else resolve(db);
        };
        request.onerror = () => resolve(null);
    });
}

function request(db, store, mode, action) {
    return new Promise((resolve, reject) => {
        const tx = db.transaction(store, mode);
        const req = action(tx.objectStore(store));
        tx.oncomplete = () => resolve(req.result);
        tx.onerror = () => reject(tx.error);
    });
}

const get = (db, store, key) => request(db, store, "readonly", s => s.get(key));
const getAll = (db, store) => request(db, store, "readonly", s => s.getAll());
const put = (db, store, value) => request(db, store, "readwrite", s => s.put(value));

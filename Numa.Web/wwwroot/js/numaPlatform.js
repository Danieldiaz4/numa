// Integración con el navegador: visibilidad de la app (para el bloqueo y los avisos al volver) y notificaciones.

const REMINDER_TAG = "numa-reminders";

// Avisa a .NET cada vez que la app pasa a primer o segundo plano.
export function watchVisibility(dotnetRef) {
    document.addEventListener("visibilitychange", () =>
        dotnetRef.invokeMethodAsync("OnVisibilityChanged", document.visibilityState === "visible"));
}

// "unsupported", "default", "granted" o "denied".
export function notificationPermission() {
    return "Notification" in window ? Notification.permission : "unsupported";
}

export async function requestNotificationPermission() {
    if (!("Notification" in window)) return "unsupported";
    return await Notification.requestPermission();
}

// Muestra una notificación del sistema. En iOS solo funciona desde el service worker y con la PWA instalada.
export async function showNotification(title, body, tag) {
    if (notificationPermission() !== "granted") return false;
    const options = { body, tag, icon: "icon-192.png", badge: "icon-192.png" };
    const registration = await serviceWorkerRegistration();
    if (registration) {
        await registration.showNotification(title, options);
    } else {
        new Notification(title, options);
    }
    return true;
}

// Pide al navegador que despierte al service worker de vez en cuando para recordar los cargos de mañana.
// Solo existe en Chrome/Edge (sobre todo Android) con la app instalada; devuelve si se ha podido registrar.
export async function setBackgroundReminders(enabled) {
    const registration = await serviceWorkerRegistration();
    if (!registration?.periodicSync) return false;
    try {
        if (!enabled) {
            await registration.periodicSync.unregister(REMINDER_TAG);
            return false;
        }
        const status = await navigator.permissions.query({ name: "periodic-background-sync" });
        if (status.state !== "granted") return false;
        await registration.periodicSync.register(REMINDER_TAG, { minInterval: 12 * 60 * 60 * 1000 });
        return true;
    } catch {
        return false;
    }
}

// El registro del service worker, o null si no hay (sin esperar indefinidamente).
async function serviceWorkerRegistration() {
    if (!("serviceWorker" in navigator)) return null;
    return await Promise.race([
        navigator.serviceWorker.ready,
        new Promise(resolve => setTimeout(() => resolve(null), 3000)),
    ]);
}

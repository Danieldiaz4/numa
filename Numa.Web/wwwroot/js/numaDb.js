// Acceso mínimo a IndexedDB para IndexedDbRepository / IndexedDbSettingsStore.
// Para añadir un almacén: subir DB_VERSION y añadirlo a STORES (onupgradeneeded crea los que falten).

const DB_NAME = "numa";
const DB_VERSION = 3;

const STORES = {
    categories: "id",
    monthlyBudgets: "id",
    categoryBudgets: "id",
    expenses: "id",
    recurringExpenses: "id",
    monthlyIncomes: "id",
    savingsGoals: "id",
    settings: "key",
};

let dbPromise;

function openDb() {
    dbPromise ??= new Promise((resolve, reject) => {
        const request = indexedDB.open(DB_NAME, DB_VERSION);

        request.onupgradeneeded = () => {
            const db = request.result;
            for (const [name, keyPath] of Object.entries(STORES)) {
                if (!db.objectStoreNames.contains(name)) {
                    db.createObjectStore(name, { keyPath });
                }
            }
        };

        request.onsuccess = () => {
            const db = request.result;
            // Otra pestaña con una versión más nueva necesita que cerremos la conexión.
            db.onversionchange = () => {
                db.close();
                dbPromise = undefined;
            };
            resolve(db);
        };

        request.onerror = () => {
            dbPromise = undefined;
            reject(request.error);
        };
    });
    return dbPromise;
}

// Ejecuta `action` en una transacción y resuelve cuando se confirma, con el resultado de la petición devuelta.
async function run(storeName, mode, action) {
    const db = await openDb();
    return new Promise((resolve, reject) => {
        const tx = db.transaction(storeName, mode);
        const request = action(tx.objectStore(storeName));
        tx.oncomplete = () => resolve(request?.result ?? null);
        tx.onerror = () => reject(tx.error);
        tx.onabort = () => reject(tx.error);
    });
}

export const getAll = (store) => run(store, "readonly", (s) => s.getAll());

export const get = (store, key) => run(store, "readonly", (s) => s.get(key));

export const count = (store) => run(store, "readonly", (s) => s.count());

export const put = (store, value) => run(store, "readwrite", (s) => { s.put(value); });

export const putMany = (store, values) => run(store, "readwrite", (s) => {
    for (const value of values) s.put(value);
});

export const remove = (store, key) => run(store, "readwrite", (s) => { s.delete(key); });

// Pide al navegador que no borre los datos ante falta de espacio (importante en iOS).
export async function requestPersistence() {
    if (!navigator.storage?.persist) return false;
    return (await navigator.storage.persisted()) || (await navigator.storage.persist());
}

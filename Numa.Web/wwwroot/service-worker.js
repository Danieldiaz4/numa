// In development, always fetch from the network and do not enable offline support.
// This is because caching would make development more difficult (changes would not
// be reflected on the first load after each change).
self.addEventListener('fetch', () => { });

// Recordatorios en segundo plano y clic en las notificaciones (también en desarrollo).
self.importScripts('./js/numaReminders.js');

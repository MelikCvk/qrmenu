// Kapak fotoğrafının yakınlaşma animasyonu, fotoğraf tamamen indirilip çözüldükten sonra başlar ("hazir" sınıfı).
// iPhone Safari aşamalı (progressive) JPEG'i animasyonlu katmanda ilk kaba taramasıyla dondurup pikselli gösteriyordu.
(() => {
    document.querySelectorAll(".m-giris-arka img, .m-giris-arka video, .tel-giris-arka").forEach((el) => {
        const hazir = () => requestAnimationFrame(() => el.classList.add("hazir"));
        if (el.tagName === "VIDEO") {
            if (el.readyState >= 2) hazir(); else el.addEventListener("loadeddata", hazir, { once: true });
            return;
        }
        const coz = () => (el.decode ? el.decode() : Promise.resolve()).then(hazir, hazir);
        if (el.complete && el.naturalWidth) coz(); else el.addEventListener("load", coz, { once: true });
    });
})();

// Yönetim paneli: işletme adından kısa ad önerisi, kopyala düğmeleri.
(() => {
    "use strict";
    document.addEventListener("click", (e) => {
        const d = e.target.closest("[data-onay]");
        if (d && !confirm(d.dataset.onay)) e.preventDefault();
    });
    const ad = document.getElementById("ad");
    const slug = document.getElementById("slug");
    const onizleme = document.getElementById("slug-onizleme");
    if (ad && slug) {
        let elle = slug.value.length > 0;
        const harf = { ç: "c", ğ: "g", ı: "i", İ: "i", ö: "o", ş: "s", ü: "u", Ç: "c", Ğ: "g", Ö: "o", Ş: "s", Ü: "u" };
        const uret = (s) => s.replace(/[çğıİöşüÇĞÖŞÜ]/g, (c) => harf[c]).toLowerCase()
            .replace(/[^a-z0-9]+/g, "-").replace(/^-+|-+$/g, "").slice(0, 40);
        const alt = document.getElementById("slug-alt");
        const goster = () => {
            if (onizleme) onizleme.textContent = slug.value || "deniz-kafe";
            if (alt) alt.textContent = slug.value || "deniz-kafe";
        };
        ad.addEventListener("input", () => { if (!elle) { slug.value = uret(ad.value); goster(); } });
        slug.addEventListener("input", () => { elle = slug.value.length > 0; goster(); });
    }
    // Gönderimde basılan düğmede yükleniyor göstergesi
    document.addEventListener("submit", (e) => {
        if (e.defaultPrevented) return;
        const d = e.submitter;
        if (d && !d.hasAttribute("data-bekle")) d.classList.add("yukleniyor");
    });
    window.addEventListener("pageshow", () => document.querySelectorAll(".yukleniyor").forEach((d) => d.classList.remove("yukleniyor")));
    // "+ Yeni işletme": katlı formu açıp oraya git
    document.querySelectorAll("[data-ac]").forEach((a) => a.addEventListener("click", () => {
        const d = document.getElementById(a.dataset.ac);
        if (d) { d.open = true; setTimeout(() => d.querySelector("input")?.focus(), 50); }
    }));
    // İşletme listesinde arama
    const ara = document.querySelector("[data-ara-liste]");
    if (ara) {
        const kucuk = (t) => t.toLocaleLowerCase("tr");
        const satirlar = [...document.querySelectorAll(`#${ara.dataset.araListe} [data-ara]`)];
        const bos = document.querySelector("[data-ara-bos]");
        ara.addEventListener("input", () => {
            const q = kucuk(ara.value.trim());
            let gorunen = 0;
            satirlar.forEach((li) => { const g = !q || kucuk(li.dataset.ara).includes(q); li.hidden = !g; if (g) gorunen++; });
            if (bos) bos.hidden = gorunen > 0;
        });
    }
    // Alan adı kurulumu sürerken sayfa kendini yeniler (adımlar arka planda ilerler)
    const yenile = document.querySelector("[data-yenile]");
    if (yenile) setTimeout(() => location.reload(), Number(yenile.dataset.yenile) || 20000);
    document.querySelectorAll("[data-kopyala]").forEach((d) => {
        d.addEventListener("click", async () => {
            const hedef = document.getElementById(d.dataset.kopyala);
            try {
                await navigator.clipboard.writeText(hedef.textContent.trim());
                const eski = d.textContent;
                d.textContent = "Kopyalandı";
                setTimeout(() => { d.textContent = eski; }, 1500);
            } catch { /* panoya erişim yoksa elle seçilir */ }
        });
    });
})();

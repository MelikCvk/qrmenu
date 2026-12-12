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

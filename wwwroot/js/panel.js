// İşletme paneli: silme onayı, kaydedilmemiş fiyat uyarısı, kopyalama, yazdırma.
(() => {
    "use strict";

    // Silme gibi geri alınamaz işlemlerden önce sor
    document.addEventListener("click", (e) => {
        const d = e.target.closest("[data-onay]");
        if (d && !confirm(d.dataset.onay)) e.preventDefault();
    });

    // Fiyat değiştirip kaydetmeden sayfadan çıkılırsa uyar
    const form = document.getElementById("menu-formu");
    if (form) {
        let degisti = false;
        form.addEventListener("input", (e) => { if (e.target.matches("input[name^='fiyat']")) degisti = true; });
        form.addEventListener("submit", () => { degisti = false; });
        window.addEventListener("beforeunload", (e) => { if (degisti) { e.preventDefault(); e.returnValue = ""; } });
    }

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

    document.querySelectorAll("[data-yazdir]").forEach((d) => d.addEventListener("click", () => window.print()));
})();

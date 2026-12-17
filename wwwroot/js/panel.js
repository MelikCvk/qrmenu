// İşletme paneli: silme onayı, kaydedilmemiş fiyat uyarısı, kopyalama, yazdırma.
(() => {
    "use strict";

    // Silme gibi geri alınamaz işlemlerden önce sor
    document.addEventListener("click", (e) => {
        const d = e.target.closest("[data-onay]");
        if (d && !confirm(d.dataset.onay)) e.preventDefault();
    });

    // Uzun süren işlemlerde (ör. çeviri) düğmeyi kilitle ve ne olduğunu göster
    document.addEventListener("submit", (e) => {
        const d = e.target.querySelector("[data-bekle]");
        if (!d) return;
        d.disabled = true;
        d.textContent = d.dataset.bekle;
        e.target.setAttribute("aria-busy", "true");
    });

    // Site içeriği: kaydedilmemiş değişiklikle sayfadan çıkılırsa uyar
    const siteFormu = document.getElementById("site-formu");
    if (siteFormu) {
        let kirli = siteFormu.dataset.kirli === "1";
        siteFormu.addEventListener("input", () => { kirli = true; });
        siteFormu.addEventListener("change", () => { kirli = true; });
        siteFormu.addEventListener("submit", () => { kirli = false; });
        window.addEventListener("beforeunload", (e) => { if (kirli) { e.preventDefault(); e.returnValue = ""; } });
    }

    // Fiyat değiştirip kaydetmeden sayfadan çıkılırsa uyar
    const form = document.getElementById("menu-formu");
    if (form) {
        let degisti = false;
        form.addEventListener("input", (e) => { if (e.target.matches("input[name^='fiyat']")) degisti = true; });
        form.addEventListener("submit", () => { degisti = false; });
        window.addEventListener("beforeunload", (e) => { if (degisti) { e.preventDefault(); e.returnValue = ""; } });
    }

    // Bir kez ayarlanan bölümler katlı gelir; başlığa dokununca açılır. Hatalı alan varsa kendiliğinden açılır.
    document.querySelectorAll("fieldset[data-katla]").forEach((f) => {
        const legend = f.querySelector(":scope > legend");
        if (!legend) return;
        f.classList.add("kapali");
        legend.setAttribute("role", "button");
        legend.tabIndex = 0;
        legend.setAttribute("aria-expanded", "false");
        const degistir = () => { const acik = f.classList.toggle("kapali") === false; legend.setAttribute("aria-expanded", String(acik)); };
        legend.addEventListener("click", degistir);
        legend.addEventListener("keydown", (e) => { if (e.key === "Enter" || e.key === " ") { e.preventDefault(); degistir(); } });
        f.addEventListener("invalid", () => { f.classList.remove("kapali"); legend.setAttribute("aria-expanded", "true"); }, true);
    });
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

    // Fotoğrafı yüklemeden önce tarayıcıda küçült: 5 MB'lık telefon fotoğrafı ~150 KB olur,
    // konum (EXIF) bilgisi de gider. Desteklemeyen tarayıcıda dosya olduğu gibi gider; sunucu sınırı denetler.
    const blobYap = (c, tur, kalite) => new Promise((r) => c.toBlob(r, tur, kalite));
    async function kucult(dosya, enBuyuk, saydam) {
        const resim = await createImageBitmap(dosya, { imageOrientation: "from-image" });
        const oran = Math.min(1, enBuyuk / Math.max(resim.width, resim.height));
        const c = document.createElement("canvas");
        c.width = Math.max(1, Math.round(resim.width * oran));
        c.height = Math.max(1, Math.round(resim.height * oran));
        const g = c.getContext("2d");
        if (!saydam) { g.fillStyle = "#fff"; g.fillRect(0, 0, c.width, c.height); }
        g.drawImage(resim, 0, 0, c.width, c.height);
        resim.close?.();
        let blob = await blobYap(c, "image/webp", 0.82);
        if (!blob || blob.type !== "image/webp") blob = saydam ? await blobYap(c, "image/png") : await blobYap(c, "image/jpeg", 0.85);
        const uzanti = { "image/webp": ".webp", "image/png": ".png" }[blob.type] || ".jpg";
        return new File([blob], dosya.name.replace(/\.[^.]+$/, "") + uzanti, { type: blob.type });
    }

    document.querySelectorAll("input[type=file][data-gorsel]").forEach((girdi) => girdi.addEventListener("change", async () => {
        const dosya = girdi.files[0];
        if (!dosya) return;
        try {
            const kucuk = await kucult(dosya, Number(girdi.dataset.gorsel), girdi.dataset.saydam === "1");
            const dt = new DataTransfer();
            dt.items.add(kucuk);
            girdi.files = dt.files;
        } catch { /* olduğu gibi gönderilir */ }
        const onizleme = document.getElementById(girdi.dataset.onizleme || "");
        if (onizleme) {
            onizleme.src = URL.createObjectURL(girdi.files[0]);
            onizleme.hidden = false;
        }
        if (girdi.dataset.gonder === "1") girdi.form.requestSubmit();
    }));

    // Görünüm: şablonlar tek seferde değil, 6'şar gelir; seçili şablon hep görünür
    const izgara = document.getElementById("sablon-izgara");
    const daha = document.getElementById("sablon-daha");
    if (izgara && daha) {
        const adim = 6;
        const secenekler = [...izgara.querySelectorAll(".sablon-secenek")];
        let gorunen = adim;
        const guncelle = () => {
            secenekler.forEach((s, i) => { s.hidden = i >= gorunen && !s.querySelector("input").checked; });
            const kalan = secenekler.filter((s) => s.hidden).length;
            daha.hidden = kalan === 0;
            daha.textContent = `Daha fazla şablon göster (${kalan})`;
        };
        daha.addEventListener("click", () => {
            const ilkYeni = secenekler.find((s) => s.hidden);
            gorunen += adim;
            guncelle();
            ilkYeni?.querySelector("input").focus({ preventScroll: true });
        });
        guncelle();
    }

    // Görünüm: seçim değiştikçe telefondaki önizlemeyi yenile
    const gorunum = document.getElementById("gorunum-formu");
    const onizleme = document.getElementById("onizleme");
    if (gorunum && onizleme) {
        gorunum.addEventListener("change", () => {
            const v = new FormData(gorunum);
            const adres = `/${encodeURIComponent(gorunum.dataset.slug)}?sablon=${encodeURIComponent(v.get("Sablon"))}&renk=${encodeURIComponent(v.get("Renk"))}`;
            onizleme.contentWindow?.location.replace(adres);
        });
    }
})();

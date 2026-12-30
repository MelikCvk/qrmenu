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

    // Her gönderimde basılan düğmede yükleniyor göstergesi (düğme kilitlenmez: işleyici adı düğmeden gelir)
    document.addEventListener("submit", (e) => {
        if (e.defaultPrevented) return;
        const d = e.submitter;
        if (d && !d.hasAttribute("data-bekle")) d.classList.add("yukleniyor");
    });
    window.addEventListener("pageshow", () => document.querySelectorAll(".yukleniyor").forEach((d) => d.classList.remove("yukleniyor")));

    // Menü ve fiyatlar: ürün arama (ad ve açıklamada; Türkçe küçük harf)
    const ara = document.getElementById("menu-ara");
    if (ara) {
        const sonuc = document.getElementById("menu-ara-sonuc");
        const satirlar = [...document.querySelectorAll(".urun-satiri[data-ara]")];
        const kutular = [...document.querySelectorAll(".kategori-kutu")];
        ara.addEventListener("input", () => {
            const q = ara.value.trim().toLocaleLowerCase("tr-TR");
            let n = 0;
            satirlar.forEach((s) => { const ok = !q || s.dataset.ara.includes(q); s.hidden = !ok; if (ok) n++; });
            kutular.forEach((k) => { k.hidden = !!q && !k.querySelector(".urun-satiri[data-ara]:not([hidden])"); });
            sonuc.textContent = q ? (n === 0 ? "Sonuç yok" : n + " ürün") : "";
        });
    }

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
                await navigator.clipboard.writeText(hedef.dataset.deger || hedef.textContent.trim());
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

    // Menü fotoğrafı / PDF (yapay zekâ ile aktarma): fotoğraflar okunaklı kalacak kadar küçültülür (2200 px), PDF olduğu gibi gider
    document.querySelectorAll("input[type=file][data-menu-dosya]").forEach((girdi) => girdi.addEventListener("change", async () => {
        const liste = document.getElementById(girdi.dataset.menuDosya);
        const dt = new DataTransfer();
        for (const dosya of [...girdi.files].slice(0, 4)) {
            if (dosya.type.startsWith("image/") && dosya.type !== "image/gif") {
                try { dt.items.add(await kucult(dosya, 2200, false)); continue; } catch { /* olduğu gibi */ }
            }
            dt.items.add(dosya);
        }
        girdi.files = dt.files;
        if (liste) liste.textContent = [...girdi.files].map((d) => d.name).join(", ");
    }));

    // Kapak videosu: telefonun 50-100 MB'lık videosu tarayıcıda yeniden kaydedilir (ilk 15 sn, en çok 1280 px,
    // sessiz, ~2 Mbps → 2-4 MB). İlk kare afiş olur: video yüklenene kadar ve oynatılamayan cihazda o görünür.
    const VIDEO_SURE = 15, VIDEO_KENAR = 1280, VIDEO_SINIR = 12_000_000;
    const videoTuru = () => window.MediaRecorder && ["video/mp4;codecs=avc1.42E01F", "video/mp4;codecs=avc1", "video/mp4",
        "video/webm;codecs=vp9", "video/webm;codecs=vp8", "video/webm"].find((t) => MediaRecorder.isTypeSupported(t));

    async function videoKucult(dosya, ilerle) {
        const tur = videoTuru();
        const v = document.createElement("video");
        v.muted = true; v.playsInline = true; v.preload = "auto";
        v.src = URL.createObjectURL(dosya);
        try {
            await new Promise((ok, hata) => { v.onloadeddata = ok; v.onerror = () => hata(new Error("okunamadi")); });
            const sure = Math.min(VIDEO_SURE, Number.isFinite(v.duration) && v.duration > 0 ? v.duration : VIDEO_SURE);
            const oran = Math.min(1, VIDEO_KENAR / Math.max(v.videoWidth, v.videoHeight));
            const c = document.createElement("canvas");
            c.width = Math.max(2, Math.round(v.videoWidth * oran / 2) * 2);
            c.height = Math.max(2, Math.round(v.videoHeight * oran / 2) * 2);
            const g = c.getContext("2d");
            g.drawImage(v, 0, 0, c.width, c.height);
            const afis = await blobYap(c, "image/jpeg", 0.82);
            if (!tur || !c.captureStream) return { video: null, afis };

            const kayit = new MediaRecorder(c.captureStream(30), { mimeType: tur, videoBitsPerSecond: 2_000_000 });
            const parcalar = [];
            kayit.ondataavailable = (e) => { if (e.data.size) parcalar.push(e.data); };
            const bitti = new Promise((ok) => { kayit.onstop = ok; });
            kayit.start(1000);
            await v.play();
            await new Promise((ok) => {
                const kare = () => {
                    g.drawImage(v, 0, 0, c.width, c.height);
                    ilerle(Math.min(1, v.currentTime / sure));
                    if (v.ended || v.currentTime >= sure) { v.pause(); ok(); return; }
                    if (v.requestVideoFrameCallback) v.requestVideoFrameCallback(kare); else requestAnimationFrame(kare);
                };
                kare();
            });
            kayit.stop();
            await bitti;
            const video = new Blob(parcalar, { type: tur.split(";")[0] });
            return { video: video.size > 0 ? video : null, afis };
        } finally {
            URL.revokeObjectURL(v.src);
        }
    }

    document.querySelectorAll("input[type=file][data-video]").forEach((girdi) => girdi.addEventListener("change", async () => {
        const dosya = girdi.files[0];
        if (!dosya) return;
        const form = girdi.form;
        const durum = document.getElementById("video-durum");
        const cubuk = document.getElementById("video-ilerleme");
        const yaz = (m) => { if (durum) durum.textContent = m; };
        form.querySelectorAll("label, button").forEach((d) => d.setAttribute("aria-disabled", "true"));
        girdi.disabled = true;
        cubuk.hidden = false; cubuk.value = 0;
        yaz("Video hazırlanıyor… Bu sayfadan ayrılmayın.");
        let sonuc = { video: null, afis: null };
        try {
            sonuc = await videoKucult(dosya, (o) => { cubuk.value = Math.round(o * 80); });
        } catch { /* küçültülemedi: uygunsa olduğu gibi gider */ }
        let video = sonuc.video;
        if (!video && /^video\/(mp4|webm)$/.test(dosya.type) && dosya.size <= VIDEO_SINIR) video = dosya;
        if (!video || video.size > VIDEO_SINIR) {
            yaz("Bu video bu tarayıcıda hazırlanamadı. Daha kısa bir video seçin ya da telefonunuzun tarayıcısından deneyin.");
            cubuk.hidden = true; girdi.disabled = false; girdi.value = "";
            form.querySelectorAll("[aria-disabled]").forEach((d) => d.removeAttribute("aria-disabled"));
            return;
        }
        const veri = new FormData(form);
        veri.set("video", video, "kapak." + (video.type.includes("webm") ? "webm" : "mp4"));
        if (sonuc.afis) veri.set("afis", sonuc.afis, "afis.jpg");
        yaz(`Yükleniyor (${(video.size / 1_000_000).toLocaleString("tr-TR", { maximumFractionDigits: 1 })} MB)…`);
        const istek = new XMLHttpRequest();
        istek.open("POST", form.action);
        istek.setRequestHeader("X-Istek", "betik");
        istek.upload.onprogress = (e) => { if (e.lengthComputable) cubuk.value = 80 + Math.round(e.loaded / e.total * 20); };
        istek.onload = () => location.reload();
        istek.onerror = () => { yaz("Yükleme olmadı. İnternet bağlantınızı kontrol edip tekrar deneyin."); cubuk.hidden = true; girdi.disabled = false; };
        istek.send(veri);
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
            const adres = `/${encodeURIComponent(gorunum.dataset.slug)}?sablon=${encodeURIComponent(v.get("Sablon"))}&renk=${encodeURIComponent(v.get("Renk"))}`
                + `&ozel=${encodeURIComponent((v.get("OzelRenk") || "").replace("#", ""))}&yazi=${encodeURIComponent(v.get("Yazi") || "")}`;
            onizleme.contentWindow?.location.replace(adres);
        });
    }

    // Ürün: hazır görsel havuzu (ürün adına uyanlar başta; seçilen fotoğraf kaydedince ürüne kopyalanır)
    const havuz = document.getElementById("havuz");
    if (havuz && typeof havuz.showModal === "function") {
        const sade = (s) => (s || "").toLocaleLowerCase("tr").replace(/ı/g, "i").replace(/ş/g, "s").replace(/ğ/g, "g").replace(/ü/g, "u").replace(/ö/g, "o").replace(/ç/g, "c").replace(/[^a-z0-9]+/g, " ").trim();
        const izgara = document.getElementById("havuz-izgara");
        const ogeler = [...izgara.querySelectorAll(".havuz-oge")];
        const ara = document.getElementById("havuz-ara");
        const puan = (oge, metin) => {
            const ad = " " + sade(metin) + " ";
            if (!ad.trim()) return 0;
            return Math.max(0, ...oge.dataset.etiket.split(",").map(sade).filter((e) => e.length > 1 && ad.includes(e)).map((e) => e.length + (ad.includes(" " + e + " ") ? 5 : 0)));
        };
        const sirala = () => {
            const urunAdi = document.getElementById("ad")?.value || "";
            const puanli = ogeler.map((o, i) => ({ o, i, p: puan(o, urunAdi) }));
            puanli.sort((a, b) => b.p - a.p || a.i - b.i);
            izgara.append(...puanli.map((x) => x.o));
            document.getElementById("havuz-oneri-yazi").hidden = !puanli.some((x) => x.p > 0);
        };
        const suz = () => {
            const q = sade(ara.value);
            ogeler.forEach((o) => { o.hidden = q.length > 0 && !sade(o.dataset.etiket).includes(q); });
        };
        document.querySelectorAll("[data-havuz-ac]").forEach((b) => b.addEventListener("click", () => {
            ara.value = ""; suz(); sirala(); havuz.showModal(); izgara.scrollTop = 0;
        }));
        havuz.querySelector("[data-havuz-kapat]").addEventListener("click", () => havuz.close());
        havuz.addEventListener("click", (e) => { if (e.target === havuz) havuz.close(); });
        ara.addEventListener("input", suz);
        ogeler.forEach((o) => o.addEventListener("click", () => {
            document.getElementById("hazir-gorsel").value = o.dataset.kod;
            const dosya = document.getElementById("gorsel");
            if (dosya) dosya.value = "";
            const on = document.getElementById("urun-onizleme");
            if (on) { on.src = o.dataset.adres; on.hidden = false; }
            const kaldir = document.querySelector("input[name=gorselKaldir]");
            if (kaldir) kaldir.checked = false;
            havuz.close();
        }));
        // Kendi fotoğrafını seçerse hazır seçim iptal
        document.getElementById("gorsel")?.addEventListener("change", () => { document.getElementById("hazir-gorsel").value = ""; });
    }
})();

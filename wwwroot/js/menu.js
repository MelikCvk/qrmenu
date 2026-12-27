// QR Menü — misafir sayfası: arama, kategori vurgusu, garson / hesap çağrısı.
(() => {
    "use strict";

    // ---------- Anlık haber: açık sipariş ya da çağrı varken masadaki değişikliği sunucu bildirir ----------
    const canliIsler = []; // { acik(): takip edilecek bir şey var mı, yenile() }
    let canliCalisiyor = false;
    const dur = (ms) => new Promise((r) => setTimeout(r, ms));
    async function canliBasla(isletme, masa) {
        if (canliCalisiyor) return;
        canliCalisiyor = true;
        let surum = "0";
        while (canliIsler.some((x) => x.acik())) {
            if (document.hidden) { await dur(1000); continue; }
            const basladi = Date.now(), kes = new AbortController(), sure = setTimeout(() => kes.abort(), 30000);
            let dinlen = 0;
            try {
                const y = await fetch(`/api/bekle?isletme=${encodeURIComponent(isletme)}&masa=${encodeURIComponent(masa)}&surum=${surum}`, { cache: "no-store", signal: kes.signal });
                if (!y.ok) throw new Error(String(y.status));
                const yeni = String((await y.json()).surum);
                if (yeni !== surum) { surum = yeni; await Promise.all(canliIsler.filter((x) => x.acik()).map((x) => x.yenile())); }
                else if (Date.now() - basladi < 1000) dinlen = 5000;
            } catch { dinlen = 5000; /* aralıklı sorgu zaten sürüyor */ }
            finally { clearTimeout(sure); }
            if (dinlen) await dur(dinlen);
        }
        canliCalisiyor = false;
    }
    // Aynı iş üst üste binmesin: sürerken gelen istek, bitince bir kez daha çalıştırır
    const sirali = (is) => {
        let suruyor = null, yine = false;
        return () => {
            if (suruyor) { yine = true; return suruyor; }
            suruyor = (async () => { try { do { yine = false; await is(); } while (yine); } finally { suruyor = null; } })();
            return suruyor;
        };
    };
    const en = document.documentElement.lang === "en";
    // Ek dillerde (ar, de…) sunucu çevirileri bir JSON bloğuyla gönderir; yoksa Türkçe kalır
    let sozluk = null;
    try { const j = document.getElementById("menu-sozluk"); if (j) sozluk = JSON.parse(j.textContent); } catch { sozluk = null; }
    const t = (tr, ing) => (en ? ing : (sozluk && sozluk[tr]) || tr);
    const azHareket = matchMedia("(prefers-reduced-motion: reduce)").matches;

    // ---------- Yenileyince kaldığı yerden devam ----------
    // Telefon tarayıcıları yenilemede adresteki #kategoriye atlıyor ya da konumu kaybediyordu (son kategori = sayfa sonu).
    // Konum oturum boyunca saklanır; yenileme ve geri dönüşte oraya dönülür. İlk açılışta (ör. paylaşılan #bağlantı) dokunulmaz.
    try {
        const anahtar = "menu-konum:" + location.pathname + location.search;
        const gecis = performance.getEntriesByType("navigation")[0];
        if ("scrollRestoration" in history) history.scrollRestoration = "manual";
        const kayitli = Number(sessionStorage.getItem(anahtar));
        if (gecis && (gecis.type === "reload" || gecis.type === "back_forward") && kayitli > 0) {
            const don = () => scrollTo(0, kayitli);
            don();
            addEventListener("load", don, { once: true });
        }
        let bekleyen = false;
        const kaydet = () => { bekleyen = false; sessionStorage.setItem(anahtar, String(Math.round(scrollY))); };
        addEventListener("scroll", () => { if (!bekleyen) { bekleyen = true; requestAnimationFrame(kaydet); } }, { passive: true });
        addEventListener("pagehide", kaydet);
    } catch { /* gizli sekme vb.: depolama yoksa tarayıcının kendi davranışı */ }

    // ---------- Sayfa içi bağlantılar (kategoriler, karolar, "Menüyü görüntüle"): adrese # yazılmaz ----------
    document.addEventListener("click", (e) => {
        const a = e.target.closest('a[href^="#"]');
        if (!a || e.defaultPrevented || e.metaKey || e.ctrlKey) return;
        const hedef = document.getElementById(a.getAttribute("href").slice(1));
        if (!hedef) return;
        e.preventDefault();
        hedef.scrollIntoView({ behavior: azHareket ? "auto" : "smooth", block: "start" });
        if (location.hash) history.replaceState(history.state, "", location.pathname + location.search);
    });

    // ---------- Arama ----------
    const ara = document.getElementById("ara");
    const bos = document.getElementById("bos");
    if (ara) {
        ara.addEventListener("input", () => {
            const q = ara.value.trim().toLocaleLowerCase("tr-TR");
            let gorunen = 0;
            document.querySelectorAll(".menu-bolum").forEach((bolum) => {
                let bolumde = 0;
                bolum.querySelectorAll(".urun").forEach((u) => {
                    const uyar = !q || u.dataset.ara.includes(q);
                    u.hidden = !uyar;
                    if (uyar) bolumde++;
                });
                bolum.hidden = bolumde === 0;
                gorunen += bolumde;
            });
            if (bos) bos.hidden = gorunen > 0;
            const vitrin = document.getElementById("vitrin");
            if (vitrin) vitrin.hidden = q.length > 0;
            document.querySelectorAll(".m-karolar, .m-kampanyalar").forEach((b) => { b.hidden = q.length > 0; });
        });
    }

    // ---------- Kaydırınca beliren kartlar (hareket azaltma tercihine saygılı) ----------
    if ("IntersectionObserver" in window && !matchMedia("(prefers-reduced-motion: reduce)").matches) {
        const gozcu = new IntersectionObserver((girdiler) => {
            girdiler.forEach((g) => {
                if (!g.isIntersecting) return;
                g.target.classList.add("gor");
                gozcu.unobserve(g.target);
            });
        }, { rootMargin: "0px 0px -6% 0px" });
        document.body.classList.add("canli");
        document.querySelectorAll(".urun, .m-karo, .m-vitrin-kart, .menu-bolum h2").forEach((el) => gozcu.observe(el));
    }

    // ---------- Sayım: hangi ürüne bakıldı, yorum düğmesine basıldı (yalnızca sayı; işletmenin istatistiği) ----------
    const sayac = document.querySelector("[data-sayac]")?.dataset.sayac;
    const say = (tur, urun) => {
        if (!sayac || !navigator.sendBeacon) return;
        try { navigator.sendBeacon("/api/olay", new Blob([JSON.stringify({ i: sayac, t: tur, u: urun })], { type: "application/json" })); } catch { /* sayım menüyü bozmasın */ }
    };
    document.addEventListener("click", (e) => { if (e.target.closest("[data-olay='yorum']")) say("yorum"); });

    // ---------- Masadan sipariş: sepet ----------
    // Sepet bu sekmede (masa başına) saklanır; fiyat yalnızca gösterim içindir, sunucu güncel fiyatı kullanır.
    let sepetDetay = null;
    const sepetPencere = document.getElementById("sepet");
    if (sepetPencere && typeof sepetPencere.showModal === "function") {
        const $ = (id) => document.getElementById(id);
        let M = {};
        try { M = JSON.parse($("sepet-metin").textContent); } catch { M = {}; }
        const sIsletme = sepetPencere.dataset.isletme, sMasa = sepetPencere.dataset.masa;
        const acikMi = sepetPencere.dataset.acik === "1";
        const SEPET = `sepet:${sIsletme}:${sMasa}`, SIPARIS = `siparis:${sIsletme}:${sMasa}`;
        const tl = (k) => "₺" + (k % 100 === 0 ? (k / 100).toLocaleString("tr-TR") : (k / 100).toLocaleString("tr-TR", { minimumFractionDigits: 2, maximumFractionDigits: 2 }));
        const oku = (a, v) => { try { return JSON.parse(sessionStorage.getItem(a)) || v; } catch { return v; } };
        let sepet = oku(SEPET, []);
        let siparisler = oku(SIPARIS, []); // [{id, durum, toplam, ozet}]
        const kaydet = () => { try { sessionStorage.setItem(SEPET, JSON.stringify(sepet)); sessionStorage.setItem(SIPARIS, JSON.stringify(siparisler)); } catch { /* depolama yok */ } };
        const cubuk = $("sepet-ac"), mesaj = $("sepet-mesaj"), gonder = $("sepet-gonder");
        const yap = (etiket, sinif, metin) => { const e = document.createElement(etiket); if (sinif) e.className = sinif; if (metin !== undefined) e.textContent = metin; return e; };

        function cubukCiz() {
            const adet = sepet.reduce((t, x) => t + x.n, 0);
            const toplam = sepet.reduce((t, x) => t + x.n * x.f, 0);
            $("sepet-sayi").textContent = adet;
            $("sepet-cubuk-toplam").textContent = tl(toplam);
            $("sepet-ozet").textContent = adet > 0 ? `${M.gor || "Sepeti gör"} · ${adet} ${M.urun || "ürün"}` : (M.gor || "Sepeti gör");
            const acikSiparis = siparisler.some((x) => ["yeni", "hazirlaniyor", "hazir"].includes(x.durum));
            cubuk.hidden = adet === 0 && siparisler.length === 0;
            cubuk.classList.toggle("bekliyor", adet === 0 && acikSiparis);
            if (adet === 0 && siparisler.length > 0) {
                const son = siparisler[siparisler.length - 1];
                $("sepet-ozet").textContent = `#${son.id} · ${M[son.durum] || son.durum}`;
                $("sepet-cubuk-toplam").textContent = son.toplam || "";
            }
        }

        function listeCiz() {
            const ul = $("sepet-liste");
            ul.replaceChildren(...sepet.map((x, i) => {
                const li = yap("li", "m-sepet-satir");
                const ad = yap("span", "m-sepet-ad", x.ad + (x.sg ? ` (${x.sg})` : ""));
                const adet = yap("div", "m-adet");
                const eksi = yap("button", "", "−"); eksi.type = "button"; eksi.setAttribute("aria-label", M.kaldir || "Kaldır");
                const sayi = yap("output", "", String(x.n));
                const arti = yap("button", "", "+"); arti.type = "button"; arti.disabled = x.n >= 20;
                eksi.addEventListener("click", () => { x.n--; if (x.n <= 0) sepet.splice(i, 1); kaydet(); ciz(); });
                arti.addEventListener("click", () => { if (x.n < 20) { x.n++; kaydet(); ciz(); } });
                adet.append(eksi, sayi, arti);
                li.append(ad, adet, yap("b", "", tl(x.n * x.f)));
                return li;
            }));
            $("sepet-bos").hidden = sepet.length > 0;
            $("sepet-toplam").textContent = tl(sepet.reduce((t, x) => t + x.n * x.f, 0));
            gonder.hidden = sepet.length === 0;
            gonder.disabled = !acikMi;
            for (const id of ["sepet-not", "sepet-toplam"]) $(id).closest("label, p, textarea").hidden = sepet.length === 0;
            $("sepet-not").hidden = sepet.length === 0;
            document.querySelector(".m-sepet-not-etiket").hidden = sepet.length === 0;
            document.querySelector(".m-sepet-ipucu").hidden = sepet.length === 0;
            const sl = $("siparislerim-liste");
            sl.replaceChildren(...siparisler.slice().reverse().map((x) => {
                const li = yap("li", "durum-" + x.durum);
                li.append(yap("span", "", `#${x.id} · ${x.ozet}`), yap("strong", "", M[x.durum] || x.durum));
                return li;
            }));
            $("siparislerim").hidden = siparisler.length === 0;
        }
        const ciz = () => { cubukCiz(); listeCiz(); };

        function mesajYaz(metin, tur) { mesaj.textContent = metin; mesaj.className = "cagri-mesaj" + (tur ? " " + tur : ""); }

        // Ürün detayındaki "Sepete ekle"
        let secili = null, adet = 1;
        const adetYaz = () => { $("detay-adet").textContent = String(adet); $("detay-azalt").disabled = adet <= 1; $("detay-arttir").disabled = adet >= 20; };
        $("detay-azalt").addEventListener("click", () => { if (adet > 1) adet--; adetYaz(); });
        $("detay-arttir").addEventListener("click", () => { if (adet < 20) adet++; adetYaz(); });
        sepetDetay = (urun, ek) => {
            secili = { urun, ek };
            adet = 1; adetYaz();
            const kutu = $("detay-sepet-secenek"), liste = $("detay-sepet-secenekler");
            const so = ek.so || [];
            liste.replaceChildren(...so.map((o, i) => {
                const l = yap("label", "m-secenek-radyo");
                const r = document.createElement("input");
                r.type = "radio"; r.name = "detay-porsiyon"; r.value = String(i);
                if (so.length === 1) r.checked = true;
                l.append(r, yap("span", "", (ek.s && ek.s[i] ? ek.s[i][0] : o[0])), yap("b", "", tl(o[1])));
                return l;
            }));
            kutu.hidden = so.length === 0;
            const d = $("detay-sepete-ekle");
            d.textContent = M.sepete || "Sepete ekle";
            d.disabled = !acikMi || !(ek.i > 0);
        };
        $("detay-sepete-ekle").addEventListener("click", () => {
            if (!secili) return;
            const { urun, ek } = secili;
            const so = ek.so || [];
            let s = "", sg = "", f = ek.f;
            if (so.length > 0) {
                const r = document.querySelector('input[name="detay-porsiyon"]:checked');
                if (!r) { $("detay-sepet-secenek").classList.add("uyar"); setTimeout(() => $("detay-sepet-secenek").classList.remove("uyar"), 900); return; }
                const i = Number(r.value);
                s = so[i][0]; f = so[i][1]; sg = ek.s && ek.s[i] ? ek.s[i][0] : s;
            }
            const var_ = sepet.find((x) => x.u === ek.i && x.s === s);
            if (var_) var_.n = Math.min(20, var_.n + adet);
            else { if (sepet.length >= 30) return; sepet.push({ u: ek.i, s, sg, ad: urun.dataset.ad, f, n: adet }); }
            kaydet(); ciz();
            const d = $("detay-sepete-ekle");
            d.textContent = "✓ " + (M.eklendi || "Sepete eklendi");
            cubuk.classList.remove("zipla"); void cubuk.offsetWidth; cubuk.classList.add("zipla");
            setTimeout(() => document.getElementById("detay")?.close(), 450);
        });

        cubuk.addEventListener("click", () => { mesajYaz("", null); listeCiz(); sepetPencere.showModal(); sepetPencere.scrollTop = 0; });
        $("sepet-kapat").addEventListener("click", () => sepetPencere.close());
        sepetPencere.addEventListener("click", (e) => { if (e.target === sepetPencere) sepetPencere.close(); });

        gonder.addEventListener("click", async () => {
            if (sepet.length === 0) return;
            gonder.disabled = true;
            try {
                const y = await fetch("/api/siparis", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ isletme: sIsletme, masa: sMasa, not: $("sepet-not").value, kalemler: sepet.map((x) => ({ urun: x.u, secenek: x.s, adet: x.n })) })
                });
                const v = await y.json().catch(() => ({}));
                if (y.ok) {
                    siparisler.push({ id: v.id, durum: v.durum, toplam: v.toplam, ozet: sepet.map((x) => `${x.n}× ${x.ad}`).join(", ").slice(0, 80) });
                    if (siparisler.length > 10) siparisler = siparisler.slice(-10);
                    sepet = []; $("sepet-not").value = "";
                    kaydet(); ciz();
                    mesajYaz("✓ " + (M.gonderildi || "Siparişiniz alındı!"), "iyi");
                    izle();
                } else {
                    mesajYaz(en || sozluk ? (M.hata || "Sipariş gönderilemedi.") : (v.hata || M.hata), "uyari");
                }
            } catch {
                mesajYaz(M.baglanti || "İnternet bağlantınızı kontrol edip tekrar deneyin.", "uyari");
            } finally {
                gonder.disabled = !acikMi;
            }
        });

        // Açık siparişlerin durumu değişince hemen, haber gelmezse 8 sn'de bir sorulur
        let izleyici = null;
        const acikSiparisler = () => siparisler.filter((x) => ["yeni", "hazirlaniyor", "hazir"].includes(x.durum));
        const izle = sirali(async () => {
            clearTimeout(izleyici);
            const aciklar = acikSiparisler();
            if (aciklar.length === 0) return;
            canliBasla(sIsletme, sMasa);
            if (!document.hidden) {
                for (const x of aciklar) {
                    try {
                        const y = await fetch(`/api/siparis/${x.id}?isletme=${encodeURIComponent(sIsletme)}&masa=${encodeURIComponent(sMasa)}`, { cache: "no-store" });
                        if (y.status === 404) { x.durum = "iptal"; continue; }
                        if (y.ok) { const v = await y.json(); x.durum = v.durum; }
                    } catch { /* sonra tekrar */ }
                }
                kaydet(); ciz();
            }
            izleyici = setTimeout(izle, 8000);
        });
        canliIsler.push({ acik: () => acikSiparisler().length > 0, yenile: izle });
        ciz();
        izle();
    }

    // ---------- Ürün detayı (karta ya da vitrine dokununca) ----------
    const detay = document.getElementById("detay");
    if (detay && typeof detay.showModal === "function") {
        const $ = (id) => document.getElementById(id);
        const ac = (urun) => {
            const d = urun.dataset;
            $("detay-ad").textContent = d.ad;
            $("detay-aciklama").textContent = d.aciklama;
            $("detay-aciklama").hidden = !d.aciklama;
            $("detay-fiyat").textContent = d.fiyat;
            $("detay-not").textContent = d.not;
            const rozet = $("detay-rozet");
            rozet.textContent = d.rozet;
            rozet.hidden = !d.rozet;
            const resim = $("detay-gorsel");
            if (d.gorsel) { resim.src = d.gorsel; resim.hidden = false; }
            else { resim.removeAttribute("src"); resim.hidden = true; }
            detay.classList.toggle("gorselsiz", !d.gorsel);
            let ek = { a: [], s: [] };
            try { ek = JSON.parse(d.ek || "{}"); } catch { /* bozuk veri: ek bilgi gösterme */ }
            const liste = (kutuId, ulId, ogeler, yaz) => {
                const ul = $(ulId);
                ul.replaceChildren(...(ogeler || []).map((o) => { const li = document.createElement("li"); yaz(li, o); return li; }));
                $(kutuId).hidden = !(ogeler && ogeler.length);
            };
            liste("detay-secenek-kutu", "detay-secenek", ek.s, (li, o) => {
                const ad = document.createElement("span"); ad.textContent = o[0];
                const f = document.createElement("b"); f.textContent = o[1];
                li.append(ad, f);
            });
            liste("detay-alerjen-kutu", "detay-alerjen", ek.a, (li, o) => { li.textContent = o; });
            // Kalori: not alanının yanında
            const kaynak = $("detay-kaynak");
            if (kaynak) { kaynak.textContent = ek.gk || ""; kaynak.hidden = !ek.gk; }
            const notMetni = [d.not, ek.k].filter(Boolean).join(" · ");
            $("detay-not").textContent = notMetni;
            // "Yanında iyi gider": önerilen ürüne dokununca o ürünün detayı açılır
            const oneriler = (ek.o || []).map((id) => document.getElementById(id)).filter(Boolean);
            liste("detay-oneri-kutu", "detay-oneri", oneriler, (li, hedef) => {
                const b = document.createElement("button");
                b.type = "button";
                b.className = "m-oneri";
                const g = hedef.dataset.gorsel;
                if (g) { const img = document.createElement("img"); img.src = g; img.alt = ""; img.width = 48; img.height = 48; img.loading = "lazy"; b.append(img); }
                const ad = document.createElement("span"); ad.textContent = hedef.dataset.ad;
                const f = document.createElement("b"); f.textContent = hedef.dataset.fiyat;
                b.append(ad, f);
                b.addEventListener("click", () => { detay.close(); ac(hedef); });
                li.append(b);
            });
            if (sepetDetay) sepetDetay(urun, ek);
            detay.showModal();
            detay.scrollTop = 0;
            const id = Number((urun.id || "").replace("u-", ""));
            if (id > 0) say("urun", id);
        };
        document.addEventListener("click", (e) => {
            if (e.target.closest("#detay")) return;
            const kart = e.target.closest(".urun");
            if (kart) { ac(kart); return; }
            const vitrinKart = e.target.closest("[data-urun]");
            const hedef = vitrinKart && document.getElementById(vitrinKart.dataset.urun);
            if (hedef) ac(hedef);
        });
        $("detay-kapat").addEventListener("click", () => detay.close());
        // Pencerenin dışına (karartılmış alana) dokununca kapat
        detay.addEventListener("click", (e) => { if (e.target === detay) detay.close(); });
    }

    // ---------- Wi-Fi: ağ adı ve şifre penceresi, şifre tek dokunuşla kopyalanır ----------
    const wifi = document.getElementById("wifi");
    if (wifi && typeof wifi.showModal === "function") {
        const kopyala = wifi.querySelector("[data-kopyala]");
        const ipucu = document.getElementById("wifi-ipucu");
        // Wi-Fi'ye dokunulunca şifre hemen panoya alınır: misafir ayarlarda yalnızca yapıştırır
        document.addEventListener("click", (e) => {
            if (!e.target.closest("[data-wifi]")) return;
            wifi.showModal();
            if (kopyala && ipucu && navigator.clipboard) {
                navigator.clipboard.writeText(kopyala.dataset.kopyala).then(() => { ipucu.hidden = false; }, () => {});
            }
        });
        wifi.addEventListener("click", (e) => { if (e.target === wifi || e.target.closest("[data-kapat]")) wifi.close(); });
        kopyala?.addEventListener("click", async () => {
            const ilk = kopyala.textContent;
            try {
                await navigator.clipboard.writeText(kopyala.dataset.kopyala);
            } catch {
                // Pano izni yoksa şifre seçili bırakılır, misafir elle kopyalar
                const r = document.createRange(); r.selectNodeContents(document.getElementById("wifi-sifre"));
                getSelection().removeAllRanges(); getSelection().addRange(r);
                return;
            }
            kopyala.textContent = kopyala.dataset.tamam;
            setTimeout(() => { kopyala.textContent = ilk; }, 2200);
        });
    }

    // ---------- Kapak videosu: veri tasarrufu ya da "hareketi azalt" açıksa oynatma, afiş kalsın ----------
    const kapakVideo = document.querySelector(".m-giris-video");
    if (kapakVideo) {
        const tasarruf = navigator.connection && navigator.connection.saveData;
        if (azHareket || tasarruf) { kapakVideo.removeAttribute("autoplay"); kapakVideo.preload = "none"; kapakVideo.pause(); }
        else {
            // Bazı tarayıcılar autoplay'i geç başlatır; kapak görünmüyorken boşuna oynamasın
            kapakVideo.play?.().catch(() => { /* oynatılamadı: afiş görünür */ });
            if ("IntersectionObserver" in window) {
                new IntersectionObserver(([g]) => { if (g.isIntersecting) kapakVideo.play?.().catch(() => {}); else kapakVideo.pause(); }).observe(kapakVideo);
            }
        }
        kapakVideo.addEventListener("error", () => { kapakVideo.removeAttribute("src"); kapakVideo.load(); });
    }

    // ---------- Kampanya kaydırıcısı: 5 sn'de bir kayar, dokununca durur ----------
    const serit = document.getElementById("kampanya-serit");
    const noktalar = document.querySelectorAll("#kampanya-noktalar span");
    if (serit && noktalar.length > 1) {
        const kartlar = [...serit.children];
        let sira = 0, durdu = false;
        const isaretle = (i) => noktalar.forEach((n, j) => n.classList.toggle("secili", i === j));
        serit.addEventListener("scroll", () => {
            const i = Math.round(serit.scrollLeft / (kartlar[0].offsetWidth + 12));
            if (i !== sira) { sira = Math.min(i, kartlar.length - 1); isaretle(sira); }
        }, { passive: true });
        ["pointerdown", "focusin"].forEach((o) => serit.addEventListener(o, () => { durdu = true; }));
        if (!matchMedia("(prefers-reduced-motion: reduce)").matches) {
            setInterval(() => {
                if (durdu || document.hidden) return;
                const r = serit.getBoundingClientRect();
                if (r.bottom < 0 || r.top > innerHeight) return; // ekranda değilken kaydırma
                const yeni = (sira + 1) % kartlar.length;
                serit.scrollTo({ left: kartlar[yeni].offsetLeft - kartlar[0].offsetLeft, behavior: "smooth" });
            }, 5000);
        }
    }

    // ---------- Kaydırırken geçerli kategoriyi vurgula ----------
    const baglantilar = [...document.querySelectorAll(".menu-kategoriler a")];
    if (baglantilar.length && "IntersectionObserver" in window) {
        const sec = (id) => baglantilar.forEach((a) => {
            const s = a.getAttribute("href") === "#" + id;
            a.classList.toggle("secili", s);
            // Yalnızca kategori şeridini yatay kaydır (scrollIntoView sayfayı da kaydırıyordu)
            if (s) {
                const serit = a.parentElement;
                const sol = a.offsetLeft - serit.offsetLeft, sag = sol + a.offsetWidth;
                if (sol < serit.scrollLeft || sag > serit.scrollLeft + serit.clientWidth)
                    serit.scrollTo({ left: sol - 16, behavior: "smooth" });
            }
        });
        const gozcu = new IntersectionObserver((girdiler) => {
            girdiler.filter((g) => g.isIntersecting).forEach((g) => sec(g.target.id));
        }, { rootMargin: "-80px 0px -70% 0px" });
        document.querySelectorAll(".menu-bolum").forEach((b) => gozcu.observe(b));
        sec(document.querySelector(".menu-bolum")?.id);
    }

    // ---------- Çağrı ----------
    const cubuk = document.getElementById("cagri");
    if (!cubuk) return;

    const isletme = cubuk.dataset.isletme;
    const masa = cubuk.dataset.masa;
    const mesaj = document.getElementById("cagri-mesaj");
    const SORMA_ARALIGI = 5000;
    const etiket = { garson: t("Garson çağır", "Call waiter"), hesap: t("Hesap iste", "Request bill") };
    const acikMetin = {
        garson: { bekliyor: t("Çağrınız iletildi", "Call sent"), yolda: t("Garson geliyor", "Waiter is coming") },
        hesap: { bekliyor: t("Hesap isteğiniz iletildi", "Bill requested"), yolda: t("Hesabınız geliyor", "Your bill is coming") }
    };
    const dugmeler = {};
    cubuk.querySelectorAll("button[data-tur]").forEach((d) => { dugmeler[d.dataset.tur] = d; });

    // Sayfa yenilense de takip sürsün: açık çağrılar bu sekmede saklanır
    const anahtar = (tur) => `cagri:${isletme}:${masa}:${tur}`;
    const takip = {};

    function mesajYaz(metin, tur) {
        mesaj.textContent = metin;
        mesaj.className = "cagri-mesaj" + (tur ? " " + tur : "");
    }

    function goster(tur, durum) {
        const d = dugmeler[tur];
        const span = d.querySelector("span");
        const acik = durum === "bekliyor" || durum === "yolda";
        d.classList.toggle("aktif", acik);
        span.textContent = acik ? acikMetin[tur][durum] : etiket[tur];
        d.setAttribute("aria-pressed", acik ? "true" : "false");
    }

    function bitir(tur, durum) {
        sessionStorage.removeItem(anahtar(tur));
        clearTimeout(takip[tur]);
        delete takip[tur];
        goster(tur, null);
        if (durum === "tamam") mesajYaz("", null);
        else if (durum === "zamanasimi") mesajYaz(t("Çağrı yanıtsız kaldı. Tekrar deneyebilirsiniz.", "No one answered. Please try again."), "uyari");
    }

    async function durumSor(tur) {
        const id = sessionStorage.getItem(anahtar(tur));
        if (!id) return;
        clearTimeout(takip[tur]);
        canliBasla(isletme, masa);
        if (document.hidden) { takip[tur] = setTimeout(sor[tur], SORMA_ARALIGI); return; }
        try {
            const y = await fetch(`/api/cagri/${id}?isletme=${encodeURIComponent(isletme)}&masa=${encodeURIComponent(masa)}`, { cache: "no-store" });
            if (y.status === 404) { bitir(tur, null); return; }
            if (y.ok) {
                const c = await y.json();
                if (c.durum === "bekliyor" || c.durum === "yolda") goster(tur, c.durum);
                else { bitir(tur, c.durum); return; }
            }
        } catch { /* bağlantı koptu; bir sonraki turda tekrar denenir */ }
        takip[tur] = setTimeout(sor[tur], SORMA_ARALIGI);
    }

    const sor = {};
    Object.keys(dugmeler).forEach((tur) => {
        sor[tur] = sirali(() => durumSor(tur));
        canliIsler.push({ acik: () => !!takip[tur], yenile: sor[tur] });
    });

    function izle(tur, c) {
        sessionStorage.setItem(anahtar(tur), String(c.id));
        goster(tur, c.durum);
        clearTimeout(takip[tur]);
        takip[tur] = setTimeout(sor[tur], SORMA_ARALIGI);
        canliBasla(isletme, masa);
    }

    async function cagir(tur) {
        if (takip[tur]) return; // zaten açık çağrı var
        const d = dugmeler[tur];
        d.disabled = true;
        try {
            const y = await fetch("/api/cagri", {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ isletme, masa, tur })
            });
            const veri = await y.json().catch(() => ({}));
            if (y.ok) {
                izle(tur, veri);
                mesajYaz(tur === "garson" ? t("Garson bilgilendirildi.", "The waiter has been notified.") : t("Hesap isteğiniz iletildi.", "Your bill request was sent."), "iyi");
            } else {
                mesajYaz(en ? "The call could not be sent. Please try again in a minute." : sozluk ? t("Çağrı iletilemedi. Lütfen tekrar deneyin.") : (veri.hata || "Çağrı iletilemedi. Lütfen tekrar deneyin."), "uyari");
            }
        } catch {
            mesajYaz(t("İnternet bağlantınızı kontrol edip tekrar deneyin.", "Check your connection and try again."), "uyari");
        } finally {
            d.disabled = false;
        }
    }

    Object.keys(dugmeler).forEach((tur) => {
        dugmeler[tur].addEventListener("click", () => cagir(tur));
        const kayitli = sessionStorage.getItem(anahtar(tur));
        if (kayitli) { takip[tur] = -1; sor[tur](); }
    });
})();

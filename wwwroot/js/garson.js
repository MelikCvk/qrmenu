// QR Menü — garson ekranı. Değişikliği sunucu anında bildirir (dinle); yeni işte ses + titreşim.
(() => {
    "use strict";

    const kok = document.getElementById("garson");
    const isletme = kok.dataset.isletme;
    // Anlık bağlantı varken yalnız güvenlik ağı; bağlantı koparsa 3 sn'de bir sorulur
    const ARALIK_ANLIK = 15000, ARALIK_YEDEK = 3000;
    let anlik = false;
    const DEPO = `garson:${isletme}`;
    // Ekran türü: "" tek ekran, "mutfak" yalnız sipariş, "garson" çağrı + hazır siparişler, "istasyon" ayrı menünün ürünleri
    const ekran = kok.dataset.ekran || "";
    const istasyon = kok.dataset.istasyon || "";
    const ekranAdi = kok.dataset.ad || "Garson ekranı";
    const BITEN_DEPO = `istasyon:${isletme}:${istasyon}`;
    const istasyonBiten = new Set(JSON.parse(sessionStorage.getItem(BITEN_DEPO) || "[]"));
    const arama = location.search.replace(/([?&])eski=[^&]*&?/, "$1").replace(/[?&]$/, "");

    // Anahtar adresin # kısmında gelir; ekranda görünmesin diye adresten silinir, bu cihazda saklanır.
    // iPhone/iPad Safari'de silinmez: "Ana Ekrana Ekle" o anki adresi alır ve uygulama tarayıcının
    // kayıtlarını göremez, anahtar adreste kalmalı.
    const ios = /iP(hone|ad|od)/.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);
    const uygulamada = matchMedia("(display-mode: standalone)").matches || navigator.standalone === true;
    let anahtar = decodeURIComponent(location.hash.slice(1));
    if (anahtar) {
        localStorage.setItem(DEPO, anahtar);
        if (!ios || uygulamada) history.replaceState(null, "", location.pathname + arama);
    } else {
        anahtar = localStorage.getItem(DEPO) || "";
        // Kısa ad değiştiyse eski adla kaydedilmiş anahtarı yeni ada taşı
        const eski = new URLSearchParams(location.search).get("eski");
        const eskiAnahtar = !anahtar && eski && localStorage.getItem(`garson:${eski}`);
        if (eskiAnahtar) { anahtar = eskiAnahtar; localStorage.setItem(DEPO, anahtar); }
    }
    if (location.search.includes("eski=")) history.replaceState(null, "", location.pathname + arama + location.hash);
    // Android'de ana ekrana eklenen garson ekranı da anahtarla açılsın
    const bildirim = document.querySelector('link[rel="manifest"]');
    if (bildirim && anahtar) bildirim.href += "&k=" + encodeURIComponent(anahtar);

    const el = (id) => document.getElementById(id);
    const perde = el("perde"), basla = el("basla"), sesDugmesi = el("ses");
    const durum = el("durum"), durumMetin = el("durum-metin");
    const acikListe = el("acik"), bitenListe = el("biten"), acikBos = el("acik-bos"), bekleyenSayi = el("bekleyen-sayi");

    let sesAcik = false, ses = null, ekranKilidi = null, sonVeri = null, saatFarki = 0, zamanlayici = null;
    const gorulen = new Set();
    const gorulenSiparis = new Set();
    const siparisBolumu = el("siparis-bolumu"), siparisAcik = el("siparis-acik"), siparisBos = el("siparis-bos"), siparisSayi = el("siparis-sayi"), siparisBiten = el("siparis-biten");
    let ilkYukleme = true;

    // ---------- Ses ve ekran ----------
    function bipCal() {
        if (!sesAcik || !ses) return;
        const t = ses.currentTime;
        [0, 0.22].forEach((g) => {
            const o = ses.createOscillator(), k = ses.createGain();
            o.type = "sine"; o.frequency.value = 880;
            k.gain.setValueAtTime(0.0001, t + g);
            k.gain.exponentialRampToValueAtTime(0.4, t + g + 0.02);
            k.gain.exponentialRampToValueAtTime(0.0001, t + g + 0.18);
            o.connect(k).connect(ses.destination);
            o.start(t + g); o.stop(t + g + 0.2);
        });
        navigator.vibrate?.([200, 100, 200]);
    }

    async function ekraniAcikTut() {
        try { if ("wakeLock" in navigator && !document.hidden) ekranKilidi = await navigator.wakeLock.request("screen"); }
        catch { /* desteklenmiyor ya da pil tasarrufu: sorun değil */ }
    }
    document.addEventListener("visibilitychange", () => {
        if (!document.hidden) { ekraniAcikTut(); sor(); }
    });

    function sesGoster() {
        sesDugmesi.setAttribute("aria-pressed", sesAcik ? "true" : "false");
        sesDugmesi.querySelector("span").textContent = sesAcik ? "Ses açık" : "Ses kapalı";
    }
    sesDugmesi.addEventListener("click", () => {
        sesAcik = !sesAcik;
        if (sesAcik && !ses) ses = new AudioContext();
        ses?.resume();
        sesGoster();
    });

    basla.addEventListener("click", () => {
        ses = new AudioContext();
        sesAcik = true;
        sesGoster();
        ekraniAcikTut();
        perde.hidden = true;
        bipCal();
    });

    // ---------- Çizim ----------
    const turAdi = { garson: "Garson", hesap: "Hesap" };
    const simdi = () => Date.now() + saatFarki;
    const dakika = (ms) => {
        const d = Math.floor((simdi() - ms) / 60000);
        return d < 1 ? "az önce" : `${d} dk`;
    };
    function yap(etiket, sinif, metin) {
        const e = document.createElement(etiket);
        if (sinif) e.className = sinif;
        if (metin !== undefined) e.textContent = metin;
        return e;
    }

    function kart(c) {
        const bekliyor = c.durum === "bekliyor";
        const k = yap("article", `kart ${c.durum} ${c.tur}`);
        if (!ilkYukleme && !gorulen.has(c.id)) k.classList.add("yeni");

        const ust = yap("div", "kart-ust");
        ust.append(yap("div", "kart-masa", c.masa));
        const tur = yap("div", "kart-tur");
        tur.append(yap("small", "", "MASA"), yap("strong", "", turAdi[c.tur] || c.tur));
        const sure = yap("div", "kart-sure");
        sure.append(yap("strong", "", dakika(c.olusturma)), yap("small", "", bekliyor ? "bekliyor" : "yolda"));
        ust.append(tur, sure);

        const d = yap("button", "", bekliyor ? "Gidiyorum" : "Tamamlandı");
        d.type = "button";
        d.addEventListener("click", () => ilerle(c.id, d));
        k.append(ust, d);
        return k;
    }

    // ---------- Siparişler ----------
    const siparisDurum = { yeni: "Yeni", hazirlaniyor: "Hazırlanıyor", hazir: "Hazır", teslim: "Teslim edildi", iptal: "İptal" };
    const sonrakiAdim = { yeni: "Hazırlamaya başla", hazirlaniyor: "Hazır", hazir: "Teslim ettim" };

    function siparisKart(s) {
        const k = yap("article", `kart siparis-kart s-${s.durum}`);
        if (!ilkYukleme && !gorulenSiparis.has(`${s.id}:${ekran === "garson" ? s.durum : ""}`)) k.classList.add("yeni");
        const ust = yap("div", "kart-ust");
        ust.append(yap("div", "kart-masa", s.masa));
        const tur = yap("div", "kart-tur");
        tur.append(yap("small", "", `SİPARİŞ #${s.id}`), yap("strong", "", siparisDurum[s.durum] || s.durum));
        const sure = yap("div", "kart-sure");
        sure.append(yap("strong", "", dakika(s.olusturma)), yap("small", "", s.toplam));
        ust.append(tur, sure);
        const ul = yap("ul", "siparis-kalem");
        s.kalemler.forEach((x) => {
            const li = yap("li");
            li.append(yap("b", "", `${x.adet}×`), yap("span", "", x.ad + (x.secenek ? ` (${x.secenek})` : "")));
            ul.append(li);
        });
        k.append(ust, ul);
        if (s.not) k.append(yap("p", "siparis-not", "Not: " + s.not));
        const alt = yap("div", "siparis-dugmeler");
        if (ekran === "istasyon") {
            // İstasyon kendi payını hazırlayınca kartı bu cihazda kapatır; siparişin genel durumu mutfak/garson ekranında ilerler
            const t = yap("button", "", "Hazırladım ✓");
            t.type = "button";
            t.addEventListener("click", () => {
                istasyonBiten.add(s.id);
                sessionStorage.setItem(BITEN_DEPO, JSON.stringify([...istasyonBiten].slice(-200)));
                if (sonVeri) ciz(sonVeri);
            });
            alt.append(t);
            k.append(alt);
            return k;
        }
        const d = yap("button", "", sonrakiAdim[s.durum] || "İlerle");
        d.type = "button";
        d.addEventListener("click", () => siparisIslem(s.id, "ilerle", d));
        const iptal = yap("button", "iptal", "İptal");
        iptal.type = "button";
        iptal.addEventListener("click", () => { if (confirm(`Masa ${s.masa} siparişi #${s.id} iptal edilsin mi?`)) siparisIslem(s.id, "iptal", iptal); });
        alt.append(d, iptal);
        k.append(alt);
        return k;
    }

    // Ekran türüne göre hangi siparişler görünür
    function gorunenSiparisler(liste) {
        if (ekran === "garson") return liste.filter((s) => s.durum === "hazir");
        if (ekran === "istasyon") return liste.filter((s) => (s.durum === "yeni" || s.durum === "hazirlaniyor") && !istasyonBiten.has(s.id));
        return liste;
    }
    function sesliSiparis(s) {
        return ekran === "garson" ? s.durum === "hazir" : ekran === "istasyon" ? s.durum === "yeni" || s.durum === "hazirlaniyor" : s.durum === "yeni";
    }

    function siparisCiz(veri) {
        const sp = veri.siparis ? { ...veri.siparis, acik: gorunenSiparisler(veri.siparis.acik) } : null;
        siparisBolumu.hidden = !sp;
        if (!sp) { siparisBiten.replaceChildren(); return; }
        siparisAcik.replaceChildren(...sp.acik.map(siparisKart));
        siparisBos.hidden = sp.acik.length > 0;
        siparisSayi.textContent = sp.acik.length;
        siparisBiten.hidden = ekran === "istasyon" || ekran === "garson";
        siparisBiten.replaceChildren(...sp.biten.slice(0, 8).map((s) => {
            const g = yap("div", "gecmis");
            g.append(yap("strong", "", `Masa ${s.masa} · Sipariş #${s.id} · ${s.toplam}`), yap("span", "", siparisDurum[s.durum] || s.durum));
            return g;
        }));
    }

    async function siparisIslem(id, islem, dugme) {
        dugme.disabled = true;
        try { await istek(`/siparisler/${id}/${islem}`, { method: "POST" }); }
        finally { sor(); }
    }

    function ciz(veri) {
        sonVeri = veri;
        siparisCiz(veri);
        acikListe.replaceChildren(...veri.acik.map(kart));
        acikBos.hidden = veri.acik.length > 0;
        bekleyenSayi.textContent = veri.acik.filter((c) => c.durum === "bekliyor").length;
        bitenListe.replaceChildren(...veri.biten.slice(0, 8).map((c) => {
            const s = yap("div", "gecmis");
            s.append(yap("strong", "", `Masa ${c.masa} · ${turAdi[c.tur] || c.tur}`),
                yap("span", "", c.durum === "zamanasimi" ? "yanıtsız kaldı" : "tamamlandı"));
            return s;
        }));
        const yeniSiparis = veri.siparis && gorunenSiparisler(veri.siparis.acik).some(sesliSiparis);
        const cagriVar = ekran !== "mutfak" && ekran !== "istasyon" && veri.acik.some((c) => c.durum === "bekliyor");
        document.title = (cagriVar || yeniSiparis ? "● " : "") + `${ekranAdi} · ${veri.isletme}`;
    }

    function baglanti(iyi, metin) {
        durum.className = "garson-durum " + (iyi ? "bagli" : "kopuk");
        durumMetin.textContent = metin;
    }

    // ---------- Sunucu ----------
    async function istek(yol, secenek = {}) {
        return fetch(`/api/garson/${encodeURIComponent(isletme)}${yol}`, {
            cache: "no-store",
            ...secenek,
            headers: { "X-Garson-Anahtari": anahtar }
        });
    }

    // Aynı anda tek sorgu: sürerken gelen haber, bitince bir kez daha sordurur (eski yanıt yenisini ezmesin)
    let soruyor = false, yineSor = false;
    async function sor() {
        if (soruyor) { yineSor = true; return; }
        soruyor = true;
        try { do { yineSor = false; await listeyiSor(); } while (yineSor); }
        finally { soruyor = false; }
    }

    // Sunucu, bir şey değişene kadar isteği açık tutar; yanıt gelince liste hemen yenilenir
    async function dinle() {
        let surum = "0";
        for (;;) {
            const basladi = Date.now(), kes = new AbortController(), sure = setTimeout(() => kes.abort(), 30000);
            let dinlen = 0;
            try {
                if (!anahtar) throw new Error("anahtar yok");
                const y = await istek(`/bekle?surum=${surum}`, { signal: kes.signal });
                if (!y.ok) throw new Error(String(y.status));
                const yeni = String((await y.json()).surum);
                anlik = true;
                if (yeni !== surum) { surum = yeni; sor(); }
                else if (Date.now() - basladi < 1000) dinlen = ARALIK_YEDEK;
            } catch {
                if (anlik) { anlik = false; sor(); }
                dinlen = ARALIK_YEDEK;
            } finally { clearTimeout(sure); }
            if (dinlen) await new Promise((r) => setTimeout(r, dinlen));
        }
    }

    async function listeyiSor() {
        clearTimeout(zamanlayici);
        if (!anahtar) { anahtarYok(); return; }
        try {
            const y = await istek("/cagrilar" + (istasyon ? `?istasyon=${encodeURIComponent(istasyon)}` : ""));
            if (y.status === 401) { anahtarYok(); return; }
            if (!y.ok) throw new Error(String(y.status));
            const veri = await y.json();
            saatFarki = veri.simdi - Date.now();
            // Ses: bu ekranı ilgilendiren yeni iş (sipariş kimliği + durum birlikte izlenir; garson ekranı "hazır" olunca öter)
            const cagriSesi = ekran !== "mutfak" && ekran !== "istasyon";
            const yeniVar = (cagriSesi && veri.acik.some((c) => c.durum === "bekliyor" && !gorulen.has(c.id)))
                || (veri.siparis && gorunenSiparisler(veri.siparis.acik).some((s) => sesliSiparis(s) && !gorulenSiparis.has(`${s.id}:${ekran === "garson" ? s.durum : ""}`)));
            ciz(veri);
            if (yeniVar && !ilkYukleme) bipCal();
            veri.acik.forEach((c) => gorulen.add(c.id));
            veri.siparis?.acik.forEach((s) => gorulenSiparis.add(`${s.id}:${ekran === "garson" ? s.durum : ""}`));
            ilkYukleme = false;
            baglanti(true, anlik ? "Bağlı · siparişler anında düşer" : "Bağlı · 3 sn'de bir yenileniyor");
        } catch {
            baglanti(false, "Bağlantı yok · yeniden deneniyor");
        }
        zamanlayici = setTimeout(sor, anlik ? ARALIK_ANLIK : ARALIK_YEDEK);
    }

    async function ilerle(id, dugme) {
        dugme.disabled = true;
        try {
            await istek(`/cagrilar/${id}/ilerle`, { method: "POST" });
        } finally {
            sor();
        }
    }

    function anahtarYok() {
        localStorage.removeItem(DEPO);
        perde.hidden = false;
        basla.hidden = true;
        el("anahtar-hata").hidden = false;
        baglanti(false, "Anahtar geçersiz");
    }

    // Süreler ("3 dk") sorma aralığı dışında da güncel kalsın
    setInterval(() => { if (sonVeri) ciz(sonVeri); }, 30000);
    sor();
    dinle();
})();

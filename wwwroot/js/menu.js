// QR Menü — misafir sayfası: arama, kategori vurgusu, garson / hesap çağrısı.
(() => {
    "use strict";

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
            const karolar = document.querySelector(".m-karolar");
            if (karolar) karolar.hidden = q.length > 0;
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
            detay.showModal();
            detay.scrollTop = 0;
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

    // ---------- Kaydırırken geçerli kategoriyi vurgula ----------
    const baglantilar = [...document.querySelectorAll(".menu-kategoriler a")];
    if (baglantilar.length && "IntersectionObserver" in window) {
        const sec = (id) => baglantilar.forEach((a) => {
            const s = a.getAttribute("href") === "#" + id;
            a.classList.toggle("secili", s);
            if (s) a.scrollIntoView({ block: "nearest", inline: "nearest" });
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
    const etiket = { garson: "Garson çağır", hesap: "Hesap iste" };
    const acikMetin = {
        garson: { bekliyor: "Çağrınız iletildi", yolda: "Garson geliyor" },
        hesap: { bekliyor: "Hesap isteğiniz iletildi", yolda: "Hesabınız geliyor" }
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
        else if (durum === "zamanasimi") mesajYaz("Çağrı yanıtsız kaldı. Tekrar deneyebilirsiniz.", "uyari");
    }

    async function sor(tur, id) {
        if (document.hidden) { takip[tur] = setTimeout(() => sor(tur, id), SORMA_ARALIGI); return; }
        try {
            const y = await fetch(`/api/cagri/${id}?isletme=${encodeURIComponent(isletme)}&masa=${encodeURIComponent(masa)}`, { cache: "no-store" });
            if (y.status === 404) { bitir(tur, null); return; }
            if (y.ok) {
                const c = await y.json();
                if (c.durum === "bekliyor" || c.durum === "yolda") goster(tur, c.durum);
                else { bitir(tur, c.durum); return; }
            }
        } catch { /* bağlantı koptu; bir sonraki turda tekrar denenir */ }
        takip[tur] = setTimeout(() => sor(tur, id), SORMA_ARALIGI);
    }

    function izle(tur, c) {
        sessionStorage.setItem(anahtar(tur), String(c.id));
        goster(tur, c.durum);
        clearTimeout(takip[tur]);
        takip[tur] = setTimeout(() => sor(tur, c.id), SORMA_ARALIGI);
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
                mesajYaz(tur === "garson" ? "Garson bilgilendirildi." : "Hesap isteğiniz iletildi.", "iyi");
            } else {
                mesajYaz(veri.hata || "Çağrı iletilemedi. Lütfen tekrar deneyin.", "uyari");
            }
        } catch {
            mesajYaz("İnternet bağlantınızı kontrol edip tekrar deneyin.", "uyari");
        } finally {
            d.disabled = false;
        }
    }

    Object.keys(dugmeler).forEach((tur) => {
        dugmeler[tur].addEventListener("click", () => cagir(tur));
        const kayitli = sessionStorage.getItem(anahtar(tur));
        if (kayitli) { takip[tur] = -1; sor(tur, kayitli); }
    });
})();

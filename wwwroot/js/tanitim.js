// Ana sayfadaki telefon canlandırması: biri menüyü kaydırıyor, kategori seçiyor,
// garson çağırıyor; çağrı yandaki garson ekranına düşüyor. Tamamen görsel, API çağrısı yok.
(() => {
    "use strict";
    const sahne = document.getElementById("sahne");
    if (!sahne) return;

    const $ = (id) => document.getElementById(id);
    const ekran = $("tel-ekran"), kaydir = $("tel-kaydir"), parmak = $("tel-parmak");
    const kategoriler = $("tel-kategoriler"), garsonDugme = $("tel-garson"), mesaj = $("tel-mesaj");
    const tablet = sahne.querySelector(".tablet"), tParmak = $("tablet-parmak");
    const tKart = $("tablet-kart"), tBos = $("tablet-bos"), tDurum = $("tablet-durum"), tDugme = $("tablet-dugme");
    const adimlar = [...$("sahne-adimlar").children];
    const giris = $("tel-giris"), girisDugme = $("tel-giris-dugme");
    const cipler = [...kategoriler.querySelectorAll("a")];

    function sifirla() {
        kaydir.scrollTop = 0;
        if (giris) {
            giris.classList.remove("acildi");
            // Fotoğrafın yavaş yakınlaşması her turda baştan başlasın
            const arka = giris.querySelector(".tel-giris-arka");
            if (arka) { arka.style.animation = "none"; void arka.offsetWidth; arka.style.animation = ""; }
        }
        cipler.forEach((c) => c.classList.remove("secili"));
        garsonDugme.classList.remove("aktif");
        garsonDugme.textContent = "Garson çağır";
        mesaj.textContent = "";
        mesaj.className = "cagri-mesaj";
        tKart.hidden = true;
        tKart.className = "kart bekliyor garson";
        tBos.hidden = false;
        tDurum.textContent = "bekliyor";
        tDugme.textContent = "Gidiyorum";
        [parmak, tParmak].forEach((p) => p.classList.remove("gorunur", "bas"));
    }

    function kartGeldi() {
        tBos.hidden = true;
        tKart.hidden = false;
        tKart.classList.add("yeni");
    }

    function garsonYolda() {
        tKart.className = "kart yolda garson";
        tDurum.textContent = "yolda";
        tDugme.textContent = "Tamamlandı";
        mesaj.textContent = "Garson geliyor.";
        mesaj.className = "cagri-mesaj iyi";
    }

    // Hareket azaltma isteyenlere canlandırma yok: son durumu sabit göster
    if (matchMedia("(prefers-reduced-motion: reduce)").matches) {
        giris?.classList.add("acildi");
        garsonDugme.classList.add("aktif");
        garsonDugme.textContent = "Çağrıldı";
        kartGeldi();
        tKart.classList.remove("yeni");
        garsonYolda();
        adimlar.forEach((a) => a.classList.add("aktif"));
        return;
    }

    // Ekranda değilken dur. rAF sekme gizliyken zaten durur.
    let gorunur = true;
    new IntersectionObserver((g) => { gorunur = g[0].isIntersecting; }).observe(sahne);

    const kare = () => new Promise(requestAnimationFrame);
    async function bekle(ms) {
        let onceki = performance.now();
        while (ms > 0) {
            const t = await kare();
            if (gorunur) ms -= Math.min(t - onceki, 100);
            onceki = t;
        }
    }

    const yumusak = (x) => (x < .5 ? 4 * x * x * x : 1 - Math.pow(-2 * x + 2, 3) / 2);
    async function kaydirTo(hedef, sure) {
        const bas = kaydir.scrollTop;
        hedef = Math.max(0, Math.min(hedef, kaydir.scrollHeight - kaydir.clientHeight));
        let gecen = 0, onceki = performance.now();
        while (gecen < sure) {
            const t = await kare();
            if (gorunur) gecen += Math.min(t - onceki, 100);
            onceki = t;
            kaydir.scrollTop = bas + (hedef - bas) * yumusak(Math.min(gecen / sure, 1));
        }
    }

    // Parmağı kutunun içinde (x, y) noktasına götür
    function parmakYer(p, x, y) { p.style.transform = `translate(${x}px, ${y}px)`; }
    function merkez(el, kutu) {
        const a = el.getBoundingClientRect(), b = kutu.getBoundingClientRect();
        // Geniş ekranda sahne büyütülür (CSS zoom); tarayıcı ölçüyü büyütülmüş verirse geri böl
        const o = b.width / kutu.offsetWidth || 1;
        return [(a.left - b.left + a.width / 2) / o, (a.top - b.top + a.height / 2) / o];
    }
    async function dokun(p, el, kutu) {
        parmakYer(p, ...merkez(el, kutu));
        p.classList.add("gorunur");
        await bekle(650);
        p.classList.add("bas");
        await bekle(180);
        p.classList.remove("bas");
    }
    async function kaydirHareketi(mesafe, sure) {
        const w = ekran.clientWidth, h = ekran.clientHeight;
        const [y1, y2] = mesafe > 0 ? [h * .72, h * .38] : [h * .38, h * .72];
        parmak.classList.add("anlik");
        parmakYer(parmak, w * .62, y1);
        await kare();
        parmak.classList.remove("anlik");
        parmak.classList.add("gorunur", "surukle");
        await bekle(250);
        parmakYer(parmak, w * .62, y2);
        await kaydirTo(kaydir.scrollTop + mesafe, sure);
        parmak.classList.remove("gorunur", "surukle");
    }

    function adim(i) { adimlar.forEach((a, j) => a.classList.toggle("aktif", j === i)); }

    async function dongu() {
        for (;;) {
            sifirla();
            sahne.classList.remove("soluk");
            adim(0);
            if (giris) {
                await bekle(1800);
                await dokun(parmak, girisDugme, ekran);
                giris.classList.add("acildi");
                parmak.classList.remove("gorunur");
                await bekle(900);
            } else {
                await bekle(1200);
            }
            await kaydirHareketi(360, 1100);
            await bekle(500);
            await kaydirHareketi(360, 1100);
            await bekle(700);

            adim(1);
            const cip = cipler[Math.min(2, cipler.length - 1)];
            if (cip) {
                await dokun(parmak, cip, ekran);
                cipler.forEach((c) => c.classList.toggle("secili", c === cip));
                const bolum = $(cip.dataset.hedef);
                parmak.classList.remove("gorunur");
                await kaydirTo(bolum.offsetTop - kategoriler.offsetHeight - 34 - 8, 900);
            }
            await bekle(1300);

            adim(2);
            await dokun(parmak, garsonDugme, ekran);
            garsonDugme.classList.add("aktif");
            garsonDugme.textContent = "Çağrıldı";
            mesaj.textContent = "Garson çağrınız iletildi.";
            mesaj.className = "cagri-mesaj iyi";
            await bekle(400);
            parmak.classList.remove("gorunur");

            adim(3);
            await bekle(500);
            kartGeldi();
            await bekle(2000);
            await dokun(tParmak, tDugme, tablet);
            garsonYolda();
            await bekle(300);
            tParmak.classList.remove("gorunur");
            await bekle(3200);

            sahne.classList.add("soluk");
            await bekle(500);
        }
    }
    dongu();
})();

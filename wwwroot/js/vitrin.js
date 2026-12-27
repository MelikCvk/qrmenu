// Ana sayfadaki tasarım vitrini: seçilen tasarımın kapağı ve menüsü telefonlarda görünür.
(() => {
    "use strict";
    const kutu = document.getElementById("tasarim-vitrini");
    if (!kutu) return;
    const $ = (id) => document.getElementById(id);
    const sahne = kutu.querySelector(".t-tasarim-sahne"), dugmeler = [...kutu.querySelectorAll("button[data-kod]")];
    let son = 0;
    const yukle = (src) => new Promise((tamam) => { const i = new Image(); i.onload = i.onerror = tamam; i.src = src; });
    kutu.addEventListener("click", async (e) => {
        const d = e.target.closest("button[data-kod]");
        if (!d) return;
        const { kod, ad, kime } = d.dataset, benim = ++son;
        const kapak = `/img/ana/t-${kod}-kapak.webp`, menu = `/img/ana/t-${kod}-menu.webp`;
        dugmeler.forEach((x) => x.setAttribute("aria-pressed", String(x === d)));
        $("tasarim-ad").textContent = ad;
        $("tasarim-kime").textContent = kime;
        const ac = $("tasarim-ac");
        if (ac) ac.href = ac.dataset.taban + kod;
        sahne.classList.add("degisiyor");
        await Promise.all([yukle(kapak), yukle(menu)]);
        if (benim !== son) return; // bu arada başka tasarıma dokunuldu
        $("tasarim-kapak").src = kapak;
        $("tasarim-kapak").alt = ad + " tasarımı, açılış kapağı";
        $("tasarim-menu").src = menu;
        $("tasarim-menu").alt = ad + " tasarımı, menü sayfası";
        sahne.classList.remove("degisiyor");
    });
})();

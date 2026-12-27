// Kâğıt menü maliyet hesaplayıcısı (/hesapla): sunucuya hiçbir şey gönderilmez.
(() => {
    const form = document.getElementById("hesap-formu");
    if (!form) return;
    const yillik = Number(form.dataset.yillik) || 4990;
    const tl = (n) => "₺" + Math.round(n).toLocaleString("tr-TR");
    const hesapla = () => {
        const v = (ad) => Math.max(0, Number(form.elements[ad].value) || 0);
        const kagit = v("masa") * v("adet") * v("fiyat") * v("basim");
        document.getElementById("hesap-kagit").textContent = tl(kagit);
        document.getElementById("hesap-qr").textContent = tl(yillik);
        const fark = kagit - yillik;
        const kutu = document.getElementById("hesap-fark");
        kutu.textContent = fark > 0 ? tl(fark) : "—";
        kutu.parentElement.classList.toggle("eksi", fark <= 0);
    };
    form.addEventListener("input", hesapla);
    hesapla();
})();

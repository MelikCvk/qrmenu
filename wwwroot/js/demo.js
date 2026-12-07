// /demo: sayfa açılınca formu kendiliğinden gönder (tek tıkla değil, sıfır tıkla giriş)
(() => {
    const f = document.getElementById("demo-formu");
    if (f && f.dataset.otomatik === "1") {
        f.querySelector("button").disabled = true;
        f.submit();
    }
})();

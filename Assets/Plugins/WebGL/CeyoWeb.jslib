mergeInto(LibraryManager.library, {
  CeyoYenile: function () { location.reload(); },
  CeyoKaydet: function (ad, p, n) {
    var a = document.createElement('a'), u = URL.createObjectURL(new Blob([HEAPU8.slice(p, p + n)]));
    a.href = u; a.download = UTF8ToString(ad); document.body.appendChild(a); a.click(); a.remove();
    setTimeout(function () { URL.revokeObjectURL(u); }, 30000);
  },
  CeyoSec: function (nesne, metot, yol, uz) {
    var N = UTF8ToString(nesne), M = UTF8ToString(metot), Y = UTF8ToString(yol);
    var ac = function () {
      var i = document.createElement('input'); i.type = 'file'; i.accept = UTF8ToString(uz) || '';
      i.onchange = function () {
        var f = i.files && i.files[0]; if (!f) return;
        f.arrayBuffer().then(function (b) { FS.writeFile(Y, new Uint8Array(b)); SendMessage(N, M, Y); }).catch(function (e) { SendMessage(N, M, 'HATA:Dosya okunamadı'); });
      };
      i.click();
    };
    ac();
  }
});

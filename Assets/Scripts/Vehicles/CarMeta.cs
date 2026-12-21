using UnityEngine;

namespace Kirvana
{
    /// <summary>
    /// Derlemede (KirvanaBuild.ImportCar) araba prefab'ina yazilan bilgiler: modifiye icin hangi malzeme boya,
    /// jant, cam, far. Bu malzemeler palete katilmaz (kendi malzemeleri olur), boylece calisirken renkleri degisebilir.
    /// </summary>
    public class CarMeta : MonoBehaviour
    {
        public string paint = "";            // boya malzemesinin adi
        public bool paintTexKeep;
        public Texture2D paintGray;          // boya dokusunun gri kopyasi (renkli dokuda boya rengi dogru ciksin)            // boya dokusu acik renkli: boyarken doku kalsin (renk carpilir)
        public string[] rims = new string[0];    // jant malzemeleri
        public string[] glass = new string[0];   // camlar
        public string[] heads = new string[0];   // on farlar (isikli)
        public int paintIndex = -1;          // LOD1 paletindeki boya hucresi
        public int lodSide = 1;
        public Color[] lodPal = new Color[0];
    }
}

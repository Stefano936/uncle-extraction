using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;

namespace UncleExtraction.Tests
{
    /// Sesion 25: cuando algo tapaba la puerta de la camioneta, el aviso mostraba el nombre interno del objeto
    /// («Transport_Cart bloquea la puerta») en los dos idiomas. Ahora viaja una clave y cada jugador la traduce.
    public class VanDoorMessageTests
    {
        GameObject root;

        [TearDown] public void TearDown() { if (root) Object.DestroyImmediate(root); }

        static string Shown(Rigidbody rb, string lang)
        {
            string before = Loc.Language; Loc.SetLanguage(lang);
            try { return Loc.Coded(Loc.Code("van.object_in_door", ("object", VanDoors.ObjectKey(rb)))); }
            finally { Loc.SetLanguage(before); }
        }

        [Test] public void Cart_IsNamedInEachLanguage_NotByItsInternalName()
        {
            root = new GameObject("Transport_Cart"); root.AddComponent<NetworkObject>(); root.AddComponent<Rigidbody>(); root.AddComponent<TransportCart>();
            var part = new GameObject("Basket"); part.transform.SetParent(root.transform);   // un collider hijo del carrito
            var rb = root.GetComponent<Rigidbody>();
            Assert.AreEqual("object.cart", VanDoors.ObjectKey(rb));
            Assert.AreEqual("El carrito bloquea la puerta", Shown(rb, Loc.EsUY));
            Assert.AreEqual("The cart is blocking the van door", Shown(rb, Loc.En));
        }

        [Test] public void Glass_AndAnyOtherObject_ReadNaturally()
        {
            root = new GameObject("Decoy_Glass"); var glass = root.AddComponent<Rigidbody>(); root.AddComponent<DecoyGlass>();
            Assert.AreEqual("Un vaso bloquea la puerta", Shown(glass, Loc.EsUY));
            Assert.AreEqual("A glass is blocking the van door", Shown(glass, Loc.En));
            var other = new GameObject("Stool_03"); var orb = other.AddComponent<Rigidbody>();
            try
            {
                Assert.AreEqual("Algo bloquea la puerta", Shown(orb, Loc.EsUY));
                Assert.AreEqual("Something is blocking the van door", Shown(orb, Loc.En));
                Assert.AreEqual("object.thing", VanDoors.ObjectKey(null), "sin cuerpo: un objeto cualquiera, sin excepcion");
            }
            finally { Object.DestroyImmediate(other); }
        }
    }
}

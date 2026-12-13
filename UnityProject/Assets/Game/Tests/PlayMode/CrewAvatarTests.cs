using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: el cuerpo de los jugadores es solo presentacion (sin colisiones ni cuerpos fisicos), hay cuatro aspectos
    /// distintos, las caras de las mallas miran hacia afuera y el jugador local solo proyecta su sombra.
    public class CrewAvatarTests
    {
        [UnityTest]
        public IEnumerator EveryLook_IsVisualOnly_AndStandsOnTheFloor()
        {
            for (int i = 0; i < CrewAvatar.Looks.Length; i++)
            {
                var av = CrewAvatar.Showcase(i, null, new Vector3(i * 2f, 50f, 0f), Quaternion.identity);
                yield return null; yield return null;
                Assert.IsTrue(av.Built); Assert.IsTrue(av.Visible);
                Assert.IsEmpty(av.GetComponentsInChildren<Collider>(true), $"{av.name} no debe chocar");
                Assert.IsEmpty(av.GetComponentsInChildren<Rigidbody>(true), $"{av.name} no lleva fisica");
                var rs = av.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                Assert.AreEqual(50f, b.min.y, 0.04f, $"{av.name}: las suelas apoyan en el piso");
                Assert.That(b.size.y, Is.InRange(1.6f, 2.05f), $"{av.name}: altura de persona");
                Assert.That(b.size.x, Is.LessThan(1.1f), $"{av.name}: ancho de persona");
                Object.Destroy(av.gameObject);
            }
        }

        [Test]
        public void Looks_AreDistinct()
        {
            for (int i = 0; i < CrewAvatar.Looks.Length; i++) for (int j = i + 1; j < CrewAvatar.Looks.Length; j++)
            {
                Assert.AreNotEqual(CrewAvatar.Looks[i].hair, CrewAvatar.Looks[j].hair);
                Color a = CrewAvatar.Looks[i].top, b = CrewAvatar.Looks[j].top;
                Assert.Greater(Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b), 0.2f, "la ropa se distingue de lejos");
            }
        }

        [Test]
        public void ToonMeshes_FaceOutwards()
        {
            AssertOutward(ToonMesh.Ellipsoid("e", Vector3.one), p => p);
            AssertOutward(ToonMesh.Loft("l", new[] { new Vector4(0f, 1f, 1f, 0f), new Vector4(1f, 1f, 1f, 0f), new Vector4(2f, 1f, 1f, 0f) }), p => new Vector3(p.x, 0f, p.z));
            AssertOutward(ToonMesh.Limb("m", 0.1f, 0.1f, 1f), p => new Vector3(p.x, p.y, p.z < 0f ? p.z : p.z > 1f ? p.z - 1f : 0f));
            AssertOutward(ToonMesh.Tube("t", new[] { Vector3.zero, Vector3.right, Vector3.right * 2f }, 0.1f), p => new Vector3(p.x < 0.01f ? -1f : p.x > 1.99f ? 1f : 0f, p.y * 20f, p.z * 20f));
        }

        static void AssertOutward(Mesh m, System.Func<Vector3, Vector3> outward)
        {
            var v = m.vertices; var t = m.triangles; int bad = 0, n = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]], g = Vector3.Cross(b - a, c - a); if (g.sqrMagnitude < 1e-12f) continue;
                n++; if (Vector3.Dot(g, outward((a + b + c) / 3f)) < -1e-7f) bad++;
            }
            Assert.Greater(n, 0); Assert.AreEqual(0, bad, $"{m.name}: caras hacia adentro de {n}");
            Object.DestroyImmediate(m);
        }

        [UnityTest]
        public IEnumerator LocalPlayer_OnlyCastsAShadow()
        {
            SceneManager.LoadScene("Bar_LastRound");
            float t = Time.realtimeSinceStartup; CrewAvatar av = null;
            // el del jugador (el barman de la barra tambien es un CrewAvatar, de vitrina y sin PlayerMotor)
            while (Time.realtimeSinceStartup - t < 10f && !(av && av.Built))
            {
                yield return null; av = null;
                foreach (var c in Object.FindObjectsByType<CrewAvatar>(FindObjectsSortMode.None)) if (c.GetComponent<PlayerMotor>()) av = c;
            }
            Assert.IsTrue(av && av.Built, "el jugador local tiene cuerpo"); Assert.IsFalse(av.Visible);
            foreach (var r in av.Root.GetComponentsInChildren<Renderer>()) Assert.AreEqual(ShadowCastingMode.ShadowsOnly, r.shadowCastingMode, r.name);
            Assert.IsEmpty(av.Root.GetComponentsInChildren<Collider>(true));
            // primera persona: las mangas propias llevan el color de la prenda del personaje
            var hands = av.GetComponent<PlayerHands>(); Assert.IsNotNull(hands);
            int sleeves = 0;
            for (int h = 0; h < 2; h++)
                foreach (var r in hands.Rig(h).GetComponentsInChildren<Renderer>(true))
                    if (r.name.StartsWith("Sleeve")) { sleeves++; Assert.AreEqual(av.Current.top, r.sharedMaterial.GetColor("_BaseColor"), r.name); }
            Assert.Greater(sleeves, 0);
        }
    }
}

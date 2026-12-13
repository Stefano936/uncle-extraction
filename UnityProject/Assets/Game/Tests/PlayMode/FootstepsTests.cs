using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace UncleExtraction.Tests
{
    /// Sesion 25: pasos segun el piso, silencio si no camina, raspado si lo arrastran, y en el bar los llevan todos.
    public class FootstepsTests
    {
        [UnityTest]
        public IEnumerator Steps_FollowTheFloor_TheWalk_AndTheDrag()
        {
            SceneManager.LoadScene("Bar_LastRound");
            float t = Time.realtimeSinceStartup; Footsteps own = null;
            while (Time.realtimeSinceStartup - t < 10f && !own) { yield return null; foreach (var f in Object.FindObjectsByType<Footsteps>(FindObjectsSortMode.None)) if (f.own) own = f; }
            Assert.IsNotNull(own, "el jugador local tiene pasos");
            var npc = Object.FindAnyObjectByType<NpcBody>(); Assert.IsNotNull(npc);
            var uncle = npc.GetComponent<Footsteps>(); Assert.IsNotNull(uncle, "el tio tiene pasos"); Assert.Greater(uncle.weight, 1f, "pisa mas pesado");

            // piso: baldosa en el salon, vereda afuera, madera en la caja de la camioneta
            var zone = ExtractionZone.Instance; Assert.IsNotNull(zone);
            Assert.AreEqual(Footsteps.Floor.Tile, Footsteps.FloorAt(new Vector3(0f, 0f, 5f)));
            Assert.AreEqual(Footsteps.Floor.Street, Footsteps.FloorAt(new Vector3(3f, 0f, LevelLayout.Current.doorZ - 3f)));
            Assert.AreEqual(Footsteps.Floor.Van, Footsteps.FloorAt(zone.GetComponent<BoxCollider>().bounds.center));

            // alguien que camina 6 m a 4 m/s pisa varias veces; quieto o caido, no. Paso fijo de 1/60 s: se cuenta a lo sumo un
            // paso por cuadro, y un cuadro largo del editor (0,33 s tras cargar la escena) recorreria mas de un paso de una vez
            Time.captureDeltaTime = 1f / 60f;
            try {
            var go = new GameObject("Walker"); go.transform.position = new Vector3(-3f, 0f, 4f);
            bool walking = true, drag = false;
            var w = go.AddComponent<Footsteps>(); w.walking = () => walking; w.dragged = () => drag;
            yield return null; yield return null;
            for (float x = 0f; x < 6f; x += 4f * Time.deltaTime) { go.transform.position = new Vector3(-3f + x, 0f, 4f); yield return null; }
            Assert.That(w.Steps, Is.InRange(4, 12), "pasos al caminar 6 m");
            Assert.AreEqual(Footsteps.Floor.Tile, w.LastFloor);
            int before = w.Steps; walking = false;
            for (float x = 0f; x < 3f; x += 4f * Time.deltaTime) { go.transform.position = new Vector3(3f - x, 0f, 4f); yield return null; }
            Assert.AreEqual(before, w.Steps, "sin caminar no hay pasos");
            drag = true;
            for (float x = 0f; x < 3f; x += 2f * Time.deltaTime) { go.transform.position = new Vector3(x, 0f, 4f); yield return null; }
            Assert.Greater(w.ScrapeVolume, 0.05f, "arrastrado raspa el piso");
            Assert.AreEqual(before, w.Steps, "arrastrado no pisa");
            Object.Destroy(go);
            } finally { Time.captureDeltaTime = 0f; }
        }
    }
}

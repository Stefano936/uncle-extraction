using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace UncleExtraction.Tests
{
    public class NightRunTests
    {
        [TestCase(false, 101, 1)]
        [TestCase(true, 101, 2)]
        [TestCase(false, 100, 2)]
        [TestCase(true, 100, 3)]
        public void IndependentBonuses(bool both, int elapsed, int stars)
            => Assert.AreEqual(stars, NightRun.Score(both, elapsed, 100));

        static void Photograph(int n)
        {
            var cam = new GameObject("Route check").AddComponent<Camera>();
            if (Camera.main) cam.CopyFrom(Camera.main);
            cam.transform.position = new Vector3(-.3f, 2.75f, -.6f);
            cam.transform.LookAt(new Vector3(0, .55f, 3.7f));
            cam.fieldOfView = 68;
            var target = new RenderTexture(960, 540, 24);
            var prev = RenderTexture.active;
            var frame = new Texture2D(960, 540, TextureFormat.RGB24, false);
            try
            {
                cam.targetTexture = target; cam.Render(); RenderTexture.active = target;
                frame.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); frame.Apply();
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.temporaryCachePath, $"night-{n+1}.png"), frame.EncodeToPNG());
                Debug.Log("[NightPhotos] " + Application.temporaryCachePath);
            }
            finally
            {
                RenderTexture.active = prev; cam.targetTexture = null;
                Object.Destroy(frame); target.Release(); Object.Destroy(target); Object.Destroy(cam.gameObject);
            }
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator PlayAllStagesAndRetry()
        {
            string[] keys = new string[12];
            int[] old = new int[12];
            for (int i = 0; i < keys.Length; i++)
            {
                keys[i] = "ue.tour.v1." + (i >= 6 ? "time." : "") + i % 6;
                old[i] = PlayerPrefs.GetInt(keys[i], -1);
                PlayerPrefs.DeleteKey(keys[i]);
            }
            try
            {
                SceneManager.LoadScene("Frontend");
                yield return null; yield return null;
                var menu = Object.FindAnyObjectByType<FrontendMenu>();
                menu.Show(FrontendMenu.Page.Solo);
                GameObject.Find("Tour").GetComponent<Button>().onClick.Invoke();
                yield return null;
                Assert.IsFalse(GameObject.Find("Night_1").GetComponent<Button>().interactable);
                GameObject.Find("Night_0").GetComponent<Button>().onClick.Invoke();
                yield return null;
                for (int i = 0; i < 400 && !PlayerControls.Local; i++) yield return null;
                Assert.IsNotNull(PlayerControls.Local);
                var r = RoundDirector.Instance;
                Assert.IsNotNull(r.Tour);
                for (int n = 0; n < 6; n++)
                {
                    yield return null; yield return null;
                    var run = r.Tour;
                    Assert.AreEqual(n, run.Index);
                    Assert.AreEqual(run.Current.seconds, r.TimeLimit);
                    Assert.AreEqual(n == 3 || n == 5, GameObject.Find("Challenge_Narrow") != null);
                    Assert.AreEqual(n >= 4, GameObject.Find("Divider") != null);
                    Assert.AreEqual(n == 1 || n == 5, TransportCart.Instance.transform.position.x > 14);
                    if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ueNightPhotos") >= 0)
                        Photograph(n);
                    var p = run.Current.first;
                    run.Tick(new Vector3(p.x, 1, p.y), 0);
                    run.Tick(new Vector3(p.x, 1, p.y), 0);
                    Assert.AreEqual(run.Current.seconds + 15, r.TimeLimit);
                    r.SetElapsedForTest(r.TimeLimit + 1);
                    yield return null; yield return null;
                    Assert.AreEqual(RoundState.Timeout, r.State);
                    Assert.AreEqual(0, NightRun.Stars(n));
                    r.Restart();
                    yield return null; yield return null;
                    Assert.AreEqual(0, run.Seals);
                    foreach (var pos in new[] { p, run.Current.second })
                        run.Tick(new Vector3(pos.x, 1, pos.y), 0);
                    r.OnExtracted();
                    Assert.AreEqual(3, NightRun.Stars(n));
                    if (n < 5) Assert.IsTrue(NightRun.Open(n + 1));
                    if (n < 5)
                    {
                        yield return new WaitForSecondsRealtime(.6f);
                        var results = GameObject.Find("Results");
                        Assert.IsNotNull(results);
                        results.transform.Find("Retry").GetComponent<Button>().onClick.Invoke();
                    }
                    else run.Advance(r);
                }
                Assert.AreEqual(5, r.Tour.Index);
                Assert.AreEqual(RoundState.Success, r.State);
            }
            finally
            {
                for (int i = 0; i < keys.Length; i++)
                    if (old[i] < 0) PlayerPrefs.DeleteKey(keys[i]); else PlayerPrefs.SetInt(keys[i], old[i]);
                PlayerPrefs.Save();
                NightRun.Pending = -1;
            }
        }
    }
}

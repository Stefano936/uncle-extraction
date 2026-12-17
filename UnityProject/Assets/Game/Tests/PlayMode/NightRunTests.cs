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

        [Test]
        public void StageForcesRespectCoverAndBounds()
        {
            var p = new Vector3(1, 1, 5.85f);
            Assert.Greater(Venue.Motion(1,p,Vector3.zero,2,false).x, 1);
            Assert.Less(Venue.Motion(1,p,Vector3.zero,6,false).x, -1);
            Assert.AreEqual(Vector3.zero, Venue.Motion(1,p,Vector3.zero,2,true));
            Assert.Less(Venue.Motion(3,p,Vector3.zero,2,true).x, -1);
            Assert.AreEqual(Vector3.zero, Venue.Motion(3,Vector3.zero,Vector3.zero,2,false));
            Assert.Greater(Venue.Motion(5,new Vector3(-2.6f,0,4),Vector3.forward,0,false).z,1.5f);
            for (int i = 0; i < 6; i++)
                Assert.AreEqual(Vector3.forward,Venue.Motion(i,Vector3.back*6,Vector3.forward,2,false));
        }

        // Flood the walkable floor at player radius. Ignore mobile bodies and the hinged door.
        static void CheckRoute(NightRun run)
        {
            Physics.SyncTransforms();
            var pending = new System.Collections.Generic.Queue<Vector2Int>();
            var seen = new System.Collections.Generic.HashSet<Vector2Int>();
            var hits = new Collider[32];
            pending.Enqueue(new Vector2Int(4,12));
            bool home=false, first=false, second=false, exit=false;
            var start = NpcBrain.Instance.transform.position;
            while (pending.Count>0)
            {
                var cell = pending.Dequeue();
                if (!seen.Add(cell) || Mathf.Abs(cell.x)>34 || cell.y < -6 || cell.y > 38) continue;
                Vector2 xy = (Vector2)cell * .25f;
                var bottom = new Vector3(xy.x,.38f,xy.y);
                int count = Physics.OverlapCapsuleNonAlloc(bottom,bottom+Vector3.up*1.12f,.33f,hits,~0,QueryTriggerInteraction.Ignore);
                bool blocked=false;
                for (int i=0;i<count;i++) if (!hits[i].attachedRigidbody) { blocked=true; break; }
                if (blocked) continue;
                first |= (xy-run.Current.first).magnitude < .45f;
                second |= (xy-run.Current.second).magnitude < .45f;
                home |= (xy-new Vector2(start.x,start.z)).magnitude < .85f;
                exit |= (xy-new Vector2(0,-1.5f)).magnitude < .3f;
                if (home && first && second && exit) return;
                pending.Enqueue(cell+Vector2Int.right); pending.Enqueue(cell+Vector2Int.left);
                pending.Enqueue(cell+Vector2Int.up); pending.Enqueue(cell+Vector2Int.down);
            }
            Assert.Fail($"Night {run.Index}: uncle={home} first={first} second={second} exit={exit}");
        }

        static void Photograph(int n)
        {
            var local = PlayerControls.Local.GetComponentsInChildren<Renderer>();
            bool[] old = System.Array.ConvertAll(local, item => item.forceRenderingOff);
            foreach (var item in local) item.forceRenderingOff=true;
            var cam = new GameObject("Route check").AddComponent<Camera>();
            if (Camera.main) cam.CopyFrom(Camera.main);
            cam.transform.position = new Vector3(0, 2.45f, -1.55f);
            cam.transform.LookAt(new Vector3(n==2 ? -2 : 0, 1.16f, 4.4f));
            cam.fieldOfView = 65;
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
                for (int i=0;i<local.Length;i++) local[i].forceRenderingOff=old[i];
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
                    if (n > 0)
                    {
                        Assert.IsNotNull(GameObject.Find("Venue_" + n));
                        Assert.IsNull(GameObject.Find("Bar_Counter"));
                    }
                    CheckRoute(run);
                    if (!run.SkipCart)
                    {
                        var cart = TransportCart.Instance;
                        var box = Physics.OverlapBox(cart.SpawnPos+Vector3.up*.6f,new Vector3(.49f,.48f,.79f),
                            Quaternion.identity,~0,QueryTriggerInteraction.Ignore);
                        foreach (var hit in box)
                            Assert.IsTrue(hit.attachedRigidbody, $"Night {n}: cart inside {hit.name}");
                    }
                    Assert.AreEqual(run.Current.seconds, r.TimeLimit);
                    Assert.AreEqual(n == 3, GameObject.Find("Challenge_Narrow") != null);
                    Assert.AreEqual(n == 4, GameObject.Find("Divider") != null);
                    Assert.AreEqual(n == 1 || n == 5, TransportCart.Instance.transform.position.x > 14);
                    if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-ueNightPhotos") >= 0)
                        Photograph(n);
                    if (n == 4)
                    {
                        var body = PlayerControls.Local.GetComponent<Rigidbody>();
                        var chip = new Vector3(-3.7f,body.position.y,3.12f);
                        body.position = chip;
                        yield return new WaitForSeconds(.8f);
                        Assert.Less(GameObject.Find("Shortcut").transform.position.y,-.5f);
                    }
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
                    if (n == 4) Assert.Greater(GameObject.Find("Shortcut").transform.position.y,.5f);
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

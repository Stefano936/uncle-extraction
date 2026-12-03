using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction
{
    /// Activa el posproceso en la camara local solo en escenas que lo definen (Bar_LastRound, con su volumen). El prefab del
    /// jugador es comun a todas las escenas: en los laboratorios el posproceso no aporta nada y cuesta un pase por cuadro.
    public class ScenePostFx : MonoBehaviour
    {
        Camera last;
        ColorAdjustments grade;
        float interiorExposure, streetBlend;
        Color interiorWhite;

        void Start()
        {
            var volume = GetComponent<Volume>();
            if (!volume || !volume.profile || !volume.profile.TryGet(out grade)) return;
            interiorExposure = grade.postExposure.value;
            interiorWhite = grade.colorFilter.value;
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            if (cam != last)
            {
                last = cam;
                cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            }
            var layout = LevelLayout.Current;
            if (!grade || !layout) return;
            // La mezcla cruza el umbral en tres metros para evitar saltos al entrar y salir.
            float exterior = Mathf.InverseLerp(layout.doorZ + 1.5f, layout.doorZ - 1.5f, cam.transform.position.z);
            float rate = exterior > streetBlend ? 1.8f : 3f;
            streetBlend = Mathf.Lerp(streetBlend, exterior, 1f - Mathf.Exp(-rate * Time.deltaTime));
            grade.postExposure.value = interiorExposure + 0.30f * streetBlend;
            grade.colorFilter.Override(Color.Lerp(interiorWhite, new Color(0.92f, 0.96f, 1f), streetBlend));
        }
    }
}

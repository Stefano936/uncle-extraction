using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UncleExtraction
{
    /// Activa el posproceso en la camara local solo en escenas que lo definen (Bar_LastRound, con su volumen). El prefab del
    /// jugador es comun a todas las escenas: en los laboratorios el posproceso no aporta nada y cuesta un pase por cuadro.
    /// Mientras se conecta (sin camara principal) lo pone en la camara general de la escena.
    public class ScenePostFx : MonoBehaviour
    {
        Camera last;
        ColorAdjustments grade;
        float originalExposure, exterior;
        Color whitePoint;

        void Start()
        {
            var volume = GetComponent<Volume>();
            if (!volume || !volume.profile || !volume.profile.TryGet(out grade)) return;
            originalExposure = grade.postExposure.value;
            whitePoint = grade.colorFilter.value;
        }

        void LateUpdate()
        {
            if (!grade || !last || !LevelLayout.Current) return;
            float distance = LevelLayout.Current.doorZ - last.transform.position.z;
            float target = Mathf.InverseLerp(-1.5f, 1.5f, distance);
            float rate = target > exterior ? 1.8f : 3f;
            exterior = Mathf.Lerp(exterior, target, 1f - Mathf.Exp(-rate * Time.deltaTime));
            grade.postExposure.value = originalExposure + 0.25f * exterior;
            grade.colorFilter.value = Color.Lerp(whitePoint, new Color(0.93f, 0.97f, 1f), exterior);
        }

        void Update()
        {
            var cam = Camera.main;
            // conectando todavia no hay camara del jugador: la general (Overview_Camera) tambien lleva el posproceso
            if (!cam) foreach (var c in Camera.allCameras) if (!cam || c.depth > cam.depth) cam = c;
            if (!cam || cam == last) return;
            last = cam;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.dithering = true; // sesion 25: quita el escalonado de los degradados oscuros (niebla, vineta, techo)
        }
    }
}

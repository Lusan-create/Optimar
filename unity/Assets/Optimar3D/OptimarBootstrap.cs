// Monta a demonstração sozinho ao apertar Play em qualquer cena deste projeto: não precisa arrastar nada na cena.
using UnityEngine;

public static class OptimarBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Build()
    {
        if (Object.FindObjectOfType<OptimarCalibration>() != null) return;
        foreach (var l in Object.FindObjectsOfType<Light>()) Object.Destroy(l.gameObject);   // a demo cria a própria luz

        var root = new GameObject("Optimar100");
        var calib = root.AddComponent<OptimarCalibration>();
        root.AddComponent<OptimarModel>().calib = calib;

        var camGo = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
        var cam = camGo.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(.1f, .15f, .2f);
        cam.nearClipPlane = 0.01f; cam.fieldOfView = 38;
        var orbit = camGo.GetComponent<OrbitCamera>();
        if (orbit == null) orbit = camGo.AddComponent<OrbitCamera>();   // "??" não funciona com objetos Unity

        var ui = root.AddComponent<OptimarUI>();
        ui.calib = calib; ui.cam = orbit;
    }
}

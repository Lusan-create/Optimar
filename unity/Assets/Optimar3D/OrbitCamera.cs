// Câmera orbital: botão direito gira, botão do meio desloca, roda dá zoom. Focus() anima até as vistas prontas.
using UnityEngine;

public class OrbitCamera : MonoBehaviour
{
    public Vector3 target = new Vector3(0, 1.4f, 0);
    public float distance = 6.4f, yaw = 35f, pitch = 25f;
    // Vistas: geral, relógio, contato (alvo em unidades Unity, 1 = 100 mm)
    static readonly Vector3[] Targets = { new Vector3(0, 1.4f, 0), new Vector3(0, 2.22f, -0.2f), new Vector3(0, 1.12f, -0.2f) };
    static readonly float[] Dists = { 6.4f, 1.3f, 1.0f }, Yaws = { 35f, 15f, 30f }, Pitches = { 25f, 6f, 10f };
    int focus = -1;

    public void Focus(int i) => focus = i;

    void LateUpdate()
    {
        if (Input.GetMouseButton(1)) { yaw += Input.GetAxis("Mouse X") * 4f; pitch = Mathf.Clamp(pitch - Input.GetAxis("Mouse Y") * 4f, 2f, 85f); focus = -1; }
        if (Input.GetMouseButton(2)) { target -= (transform.right * Input.GetAxis("Mouse X") + transform.up * Input.GetAxis("Mouse Y")) * distance * 0.03f; focus = -1; }
        distance = Mathf.Clamp(distance * (1 - Input.mouseScrollDelta.y * 0.1f), 0.5f, 15f);
        if (focus >= 0)
        {
            float k = 1 - Mathf.Exp(-Time.deltaTime * 4f);
            target = Vector3.Lerp(target, Targets[focus], k);
            distance = Mathf.Lerp(distance, Dists[focus], k);
            yaw = Mathf.LerpAngle(yaw, Yaws[focus], k);
            pitch = Mathf.Lerp(pitch, Pitches[focus], k);
        }
        var rot = Quaternion.Euler(pitch, -yaw, 0);
        transform.SetPositionAndRotation(target + rot * new Vector3(0, 0, -distance), rot);
    }
}

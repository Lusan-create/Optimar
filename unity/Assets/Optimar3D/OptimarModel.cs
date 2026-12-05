// Modelo 3D aproximado do Optimar 100 montado com primitivas (sem assets externos).
// Medidas em mm, como na versão three.js; 1 unidade Unity = 100 mm. O "frente" da máquina fica em -Z.
using UnityEngine;

public class OptimarModel : MonoBehaviour
{
    const float U = 0.01f;
    const float SpindleTop0 = 110f, StemBot = 158f, BodyY = 222f, BodyR = 30f, SpZ = 20f;

    public OptimarCalibration calib;
    Transform spindle, plunger, needle, counterNeedle, wheel;
    TextMesh lcd;
    Font font;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, -z) * U;

    Material Mat(Color c, float metal, float smooth)
    {
        var sh = Shader.Find("Universal Render Pipeline/Lit");   // projeto URP
        if (sh == null) sh = Shader.Find("Standard");               // pipeline padrão (Built-in)
        var m = new Material(sh) { color = c };
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        return m;
    }

    GameObject Prim(PrimitiveType t, Material m, Vector3 posMm, Vector3 sizeMm, Transform parent, Vector3? euler = null)
    {
        var g = GameObject.CreatePrimitive(t);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = V(posMm.x, posMm.y, posMm.z);
        g.transform.localEulerAngles = euler ?? Vector3.zero;
        g.transform.localScale = sizeMm * U;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }
    GameObject Box(float w, float h, float d, Material m, float x, float y, float z, Transform p) => Prim(PrimitiveType.Cube, m, new Vector3(x, y, z), new Vector3(w, h, d), p);
    // Cilindro do Unity tem altura 2 e raio 0,5: escala (2r, h/2, 2r). eixo = "x" ou "z" deita o cilindro.
    GameObject Cyl(float r, float h, Material m, float x, float y, float z, Transform p, char axis = 'y')
        => Prim(PrimitiveType.Cylinder, m, new Vector3(x, y, z), new Vector3(2 * r, h / 2, 2 * r), p,
                axis == 'z' ? new Vector3(90, 0, 0) : axis == 'x' ? new Vector3(0, 0, 90) : Vector3.zero);

    TextMesh Text(string s, float sizeMm, Color c, float x, float y, float z, Transform p)
    {
        var g = new GameObject("txt_" + s);
        g.transform.SetParent(p, false);
        g.transform.localPosition = V(x, y, z);
        var tm = g.AddComponent<TextMesh>();
        tm.text = s; tm.font = font; tm.fontSize = 64; tm.characterSize = sizeMm * U / 6.4f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = c;
        g.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return tm;
    }

    void Start()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");   // Unity anterior a 2022.2

        Material table = Mat(new Color(.35f, .29f, .23f), 0, .2f), body = Mat(new Color(.85f, .87f, .89f), .1f, .55f),
                 dark = Mat(new Color(.17f, .2f, .24f), .2f, .4f), blue = Mat(new Color(.12f, .37f, .66f), .1f, .5f),
                 chrome = Mat(Color.white, 1f, .92f), steel = Mat(new Color(.72f, .75f, .78f), .9f, .7f),
                 black = Mat(new Color(.08f, .09f, .1f), 0, .5f), white = Mat(new Color(.98f, .98f, .96f), 0, .3f),
                 ruby = Mat(new Color(.75f, .1f, .17f), .2f, .85f), lcdMat = Mat(new Color(.62f, .78f, .63f), 0, .2f);
        var root = transform;

        Box(1400, 20, 900, table, 0, -10, 0, root);
        // Base e painel
        Box(280, 40, 230, body, 0, 20, 0, root);
        Box(286, 6, 236, dark, 0, 3, 0, root);
        var panel = new GameObject("painel").transform; panel.SetParent(root, false);
        panel.localPosition = V(0, 26, 122); panel.localEulerAngles = new Vector3(-26, 0, 0);
        Box(200, 30, 22, body, 0, 0, 0, panel);
        Box(120, 22, 1, lcdMat, -24, 0, 11.2f, panel);
        lcd = Text("0.0000 mm", 13, new Color(.06f, .15f, .1f), -24, 0, 12, panel);
        for (int i = 0; i < 3; i++) Cyl(4, 4, i == 0 ? blue : dark, 56 + i * 13, 0, 12, panel, 'z');
        var lab = Text("OPTIMAR 100  simulação", 11, Color.white, -140.5f, 20, 0, root);
        lab.transform.localEulerAngles = new Vector3(0, 90, 0);
        Box(1, 19, 170, blue, -140.2f, 20, 0, root);
        // Volante lateral
        wheel = new GameObject("volante").transform; wheel.SetParent(root, false); wheel.localPosition = V(146, 22, 30);
        Cyl(16, 4, dark, 4, 0, 0, wheel, 'x');
        Cyl(3, 8, steel, 0, 0, 0, wheel, 'x');
        Cyl(2, 10, dark, 9, 11, 0, wheel, 'x');

        // Pinola
        Cyl(26, 50, body, 0, 65, SpZ, root);
        Cyl(20, 8, steel, 0, 94, SpZ, root);
        spindle = new GameObject("pinola").transform; spindle.SetParent(root, false);
        Cyl(7, 70, chrome, 0, 75, SpZ, spindle);
        Cyl(9, 3, steel, 0, 108.5f, SpZ, spindle);
        // Coluna e braço
        Box(46, 300, 46, body, 0, 190, -70, root);
        Box(50, 8, 50, dark, 0, 344, -70, root);
        Box(30, 26, 52, dark, 0, 178, -70, root);
        Box(22, 14, 92, steel, 0, 178, -18, root);
        Cyl(11, 16, dark, 0, 178, SpZ, root);
        Cyl(5, 22, steel, 22, 178, -70, root, 'x');
        Cyl(8, 8, black, 33, 178, -70, root, 'x');

        // Relógio comparador
        var dial = new GameObject("relogio").transform; dial.SetParent(root, false); dial.localPosition = V(0, 0, SpZ);
        Cyl(4, 40, chrome, 0, StemBot + 20, 0, dial);
        Cyl(BodyR, 22, chrome, 0, BodyY, 0, dial, 'z');
        Cyl(BodyR + 2, 4, chrome, 0, BodyY, 10, dial, 'z');                 // luneta
        Cyl(BodyR - 1.5f, 1, white, 0, BodyY, 11.5f, dial, 'z');            // mostrador
        Cyl(3, 14, chrome, 0, BodyY + BodyR + 6, 0, dial);
        Cyl(5, 6, chrome, 0, BodyY + BodyR + 14, 0, dial);
        Cyl(7, 4, chrome, 0, BodyY, -13, dial, 'z');
        var faceT = new GameObject("face").transform; faceT.SetParent(dial, false); faceT.localPosition = V(0, BodyY, 12.1f);
        for (int i = 0; i < 100; i++)
        {
            float a = i / 100f * 360f, L = i % 10 == 0 ? 3.5f : i % 5 == 0 ? 2.6f : 1.8f, r = BodyR - 2.5f - L / 2;
            var t = Box(i % 10 == 0 ? 0.6f : 0.35f, L, 0.2f, black, Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Cos(a * Mathf.Deg2Rad) * r, 0, faceT);
            t.transform.localEulerAngles = new Vector3(0, 0, -a);
            if (i % 10 == 0) Text(i.ToString(), 3.6f, Color.black, Mathf.Sin(a * Mathf.Deg2Rad) * (BodyR - 9), Mathf.Cos(a * Mathf.Deg2Rad) * (BodyR - 9), 0.1f, faceT);
        }
        Text("0,01 mm", 2.4f, Color.black, 0, -12, 0.1f, faceT);
        for (int i = 0; i < 10; i++)
        {
            float a = i * 36f * Mathf.Deg2Rad;
            Text(i.ToString(), 1.8f, Color.black, Mathf.Sin(a) * 4.2f, 10 + Mathf.Cos(a) * 4.2f, 0.1f, faceT);
        }
        needle = Needle(faceT, 0, 0, BodyR - 4, 0.9f, black);
        counterNeedle = Needle(faceT, 0, 10, 4.6f, 0.5f, black);
        Cyl(1.8f, 1, black, 0, 0, 0.6f, faceT, 'z');
        // Fuso do relógio com ponta de rubi
        plunger = new GameObject("fuso_relogio").transform; plunger.SetParent(dial, false);
        Cyl(2, 70, chrome, 0, 0, 0, plunger);
        Prim(PrimitiveType.Sphere, ruby, new Vector3(0, -35.5f, 0), Vector3.one * 4.8f, plunger);

        var lt = new GameObject("sol").AddComponent<Light>();
        lt.type = LightType.Directional; lt.shadows = LightShadows.Soft; lt.intensity = 1.2f;
        lt.transform.rotation = Quaternion.Euler(50, -30, 0);
        RenderSettings.ambientLight = new Color(.45f, .5f, .55f);
    }

    Transform Needle(Transform face, float x, float y, float len, float w, Material m)
    {
        var pivot = new GameObject("ponteiro").transform; pivot.SetParent(face, false); pivot.localPosition = V(x, y, 0.4f);
        Box(w, len + 5, 0.3f, m, 0, (len - 5) / 2, 0, pivot);
        return pivot;
    }

    void LateUpdate()
    {
        if (calib == null || needle == null) return;
        float s = calib.pos, v = calib.DialValue;
        spindle.localPosition = new Vector3(0, s * U, 0);
        plunger.localPosition = V(0, SpindleTop0 - OptimarCalibration.Preload + 37.9f + calib.PlungerTravel, 0);
        needle.localEulerAngles = new Vector3(0, 0, -(v - calib.zeroOffset) * 360f);   // horário visto de frente
        counterNeedle.localEulerAngles = new Vector3(0, 0, -v / OptimarCalibration.Range * 360f);
        wheel.localEulerAngles = new Vector3(s * 115f, 0, 0);
        lcd.text = (s < 0 ? "-" : " ") + Mathf.Abs(s).ToString("0.0000") + " mm";
    }
}

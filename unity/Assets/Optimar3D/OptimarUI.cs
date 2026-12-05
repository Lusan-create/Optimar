// Painel de controle, curva de desvio e certificado (IMGUI: não precisa de pacote de UI nem de TextMeshPro).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

public class OptimarUI : MonoBehaviour
{
    public OptimarCalibration calib;
    public OrbitCamera cam;
    Texture2D chart;
    const int CW = 460, CH = 230;
    Vector2 scroll;
    bool showCert;
    string saved;

    void Start()
    {
        chart = new Texture2D(CW, CH, TextureFormat.RGBA32, false);
        calib.Changed += () => { DrawChart(); if (calib.finished) showCert = true; };
        DrawChart();
    }

    void OnGUI()
    {
        GUI.skin.label.richText = true;
        GUILayout.BeginArea(new Rect(12, 12, 340, 400), GUI.skin.box);
        GUILayout.Label("<b><size=15>Optimar 100 · demonstração 3D</size></b>");
        GUILayout.Label("Relógio comparador 0–10 mm × 0,01 mm (DIN 878)");
        GUILayout.BeginHorizontal();
        GUI.enabled = !calib.running;
        if (GUILayout.Button("Iniciar calibração")) { showCert = false; saved = null; calib.StartCalibration(); }
        GUI.enabled = calib.running;
        if (GUILayout.Button(calib.paused ? "Continuar" : "Pausar")) calib.paused = !calib.paused;
        GUI.enabled = true;
        if (GUILayout.Button("Reiniciar", GUILayout.Width(80))) { showCert = false; calib.ResetAll(); }
        GUILayout.EndHorizontal();
        GUI.enabled = !calib.running;
        calib.useBadDut = GUILayout.Toolbar(calib.useBadDut ? 1 : 0, new[] { "Relógio bom", "Relógio desgastado" }) == 1;
        GUI.enabled = true;
        GUILayout.BeginHorizontal();
        GUILayout.Label($"Velocidade {calib.speed:0}×", GUILayout.Width(100));
        calib.speed = Mathf.Round(GUILayout.HorizontalSlider(calib.speed, 1, 20));
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        GUILayout.Label("Câmera", GUILayout.Width(60));
        if (GUILayout.Button("Geral")) cam.Focus(0);
        if (GUILayout.Button("Relógio")) cam.Focus(1);
        if (GUILayout.Button("Contato")) cam.Focus(2);
        GUILayout.EndHorizontal();
        GUILayout.Box(calib.status, GUILayout.Height(42), GUILayout.ExpandWidth(true));
        Row("Posição da pinola", calib.pos.ToString("0.0000") + " mm");
        Row("Indo para o ponto", calib.nominal.HasValue ? calib.nominal.Value.ToString("0.000") + " mm" : "—");
        Row("Último ponto lido", calib.lastRead.HasValue ? calib.lastRead.Value.nominal.ToString("0.000") + " mm" : "—");
        Row("Leitura do relógio", calib.lastRead.HasValue ? calib.lastRead.Value.reading.ToString("0.0000") + " mm" : "—");
        Row("Desvio", calib.lastRead.HasValue ? calib.lastRead.Value.dev.ToString("+0.0;-0.0") + " µm" : "—");
        GUILayout.HorizontalSlider(calib.done, 0, calib.total);
        GUILayout.Label("<color=#2ecc71><size=11>Simulação apenas: nenhuma comunicação com o Optimar real.</size></color>");
        GUILayout.EndArea();

        var cr = new Rect(Screen.width - CW - 16, Screen.height - CH - 44, CW + 4, CH + 32);
        GUI.Box(cr, "Curva de desvio  (<color=#3aa0ff>subida</color> · <color=#ff9f43>descida</color> · <color=#c678dd>repetição</color>)");
        GUI.DrawTexture(new Rect(cr.x + 2, cr.y + 28, CW, CH), chart);

        if (showCert && calib.result != null) Certificate();
    }

    static void Row(string k, string v) { GUILayout.BeginHorizontal(); GUILayout.Label(k); GUILayout.FlexibleSpace(); GUILayout.Label("<b>" + v + "</b>"); GUILayout.EndHorizontal(); }

    void Certificate()
    {
        var r = calib.result;
        float w = Mathf.Min(760, Screen.width - 40), h = Mathf.Min(620, Screen.height - 40);
        GUILayout.BeginArea(new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h), GUI.skin.window);
        GUILayout.Label("<b><size=18>Certificado de calibração (demonstração)</size></b>");
        GUILayout.Label($"Relógio comparador 0–10 mm × 0,01 mm · Optimar 100 (simulado) · DIN 878 · {System.DateTime.Now:dd/MM/yyyy}");
        GUILayout.BeginHorizontal();
        GUILayout.BeginVertical(GUILayout.Width(w * 0.45f));
        var names = new Dictionary<string, string> { { "fe", "fe · erro de indicação (subida)" }, { "fges", "fges · erro total (A + B)" }, { "fu", "fu · histerese" }, { "fw", "fw · repetibilidade (5× em 5 mm)" } };
        foreach (var kv in OptimarCalibration.Limits)
        {
            bool ok = r.Get(kv.Key) <= kv.Value;
            Row(names[kv.Key], $"{r.Get(kv.Key):0.0} / {kv.Value} µm  <color={(ok ? "#2ecc71" : "#ff5a5a")}>{(ok ? "OK" : "FORA")}</color>");
        }
        GUILayout.Label(r.ok ? "<b><size=22><color=#2ecc71>APROVADO</color></size></b>" : "<b><size=22><color=#ff5a5a>REPROVADO</color></size></b>");
        GUILayout.EndVertical();
        GUILayout.Box(chart, GUILayout.Width(w * 0.5f), GUILayout.Height(w * 0.25f));
        GUILayout.EndHorizontal();
        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label("<b>Nominal (mm)     Leitura A     Desvio A (µm)     Leitura B     Desvio B (µm)</b>");
        foreach (var p in calib.up)
        {
            var q = calib.down.First(x => Mathf.Approximately(x.nominal, p.nominal));
            GUILayout.Label($"{p.nominal,10:0.000}     {p.reading,10:0.0000}     {p.dev,8:0.0}     {q.reading,10:0.0000}     {q.dev,8:0.0}");
        }
        GUILayout.EndScrollView();
        GUILayout.BeginHorizontal();
        if (saved != null) GUILayout.Label("Salvo em " + saved);
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Salvar CSV", GUILayout.Width(110)))
        {
            saved = Path.Combine(Application.persistentDataPath, "calibracao_relogio_simulada.csv");
            File.WriteAllText(saved, calib.Csv(), System.Text.Encoding.UTF8);
        }
        if (GUILayout.Button("Fechar", GUILayout.Width(90))) showCert = false;
        GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }

    // ---- gráfico desenhado em textura
    void DrawChart()
    {
        var px = new Color32[CW * CH];
        var bg = new Color32(11, 17, 24, 255);
        for (int i = 0; i < px.Length; i++) px[i] = bg;
        chart.SetPixels32(px);
        var all = calib.up.Concat(calib.down).Concat(calib.rep).Select(p => Mathf.Abs(p.dev)).DefaultIfEmpty(0);
        float lim = Mathf.Max(10, Mathf.Ceil((all.Max() + 2) / 5) * 5);
        const int L = 10, R = 10, T = 10, B = 10;
        System.Func<float, int> X = x => Mathf.RoundToInt(L + x / OptimarCalibration.Range * (CW - L - R));
        System.Func<float, int> Y = y => Mathf.RoundToInt(B + (y + lim) / (2 * lim) * (CH - T - B));   // textura: y=0 embaixo
        for (float y = -lim; y <= lim; y += 5) Line(X(0), Y(y), X(OptimarCalibration.Range), Y(y), y == 0 ? new Color32(75, 93, 112, 255) : new Color32(29, 42, 56, 255));
        for (int x = 0; x <= 10; x++) Line(X(x), Y(-lim), X(x), Y(lim), new Color32(29, 42, 56, 255));
        Series(calib.up, new Color32(58, 160, 255, 255), X, Y);
        Series(calib.down, new Color32(255, 159, 67, 255), X, Y);
        int k = 0; foreach (var p in calib.rep) Dot(X(p.nominal) + (k++ - 2) * 4, Y(p.dev), new Color32(198, 120, 221, 255));
        chart.Apply();
    }
    void Series(List<OptimarCalibration.Point> pts, Color32 c, System.Func<float, int> X, System.Func<float, int> Y)
    {
        for (int i = 1; i < pts.Count; i++) { Line(X(pts[i - 1].nominal), Y(pts[i - 1].dev), X(pts[i].nominal), Y(pts[i].dev), c); Line(X(pts[i - 1].nominal), Y(pts[i - 1].dev) + 1, X(pts[i].nominal), Y(pts[i].dev) + 1, c); }
        foreach (var p in pts) Dot(X(p.nominal), Y(p.dev), c);
    }
    void Dot(int x, int y, Color32 c) { for (int dx = -2; dx <= 2; dx++) for (int dy = -2; dy <= 2; dy++) if (dx * dx + dy * dy <= 5) Px(x + dx, y + dy, c); }
    void Px(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < CW && y < CH) chart.SetPixel(x, y, c); }
    void Line(int x0, int y0, int x1, int y1, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
        while (true)
        {
            Px(x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * err;
            if (e2 >= dy) { err += dy; x0 += sx; }
            if (e2 <= dx) { err += dx; y0 += sy; }
        }
    }
}

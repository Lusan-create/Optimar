// Sequência de calibração simulada do Optimar 100 (mesma lógica da versão three.js).
// Só simulação: não há nenhuma comunicação serial com o equipamento real.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class OptimarCalibration : MonoBehaviour
{
    // Limites DIN 878, relógio 10 mm / 0,01 mm (linha 4 da tabela do DIN.dll do Precimar), em µm.
    public static readonly Dictionary<string, float> Limits = new Dictionary<string, float> { { "fe", 15 }, { "fges", 17 }, { "fu", 3 }, { "fw", 3 } };
    public const float Range = 10f, Step = 0.25f, Preload = 0.5f, FwPoint = 5f;
    public const int FwCount = 5;

    [Serializable] public class Dut { public float a1, a2, k, h, n; }
    public static readonly Dut Good = new Dut { a1 = 2.0f, a2 = 2.5f, k = 0.35f, h = 1.2f, n = 0.35f };
    public static readonly Dut Bad = new Dut { a1 = 4.5f, a2 = 6.5f, k = 0.90f, h = 3.6f, n = 0.60f };

    public struct Point { public float nominal, reading, dev; }
    public class Result { public float fe, fges, fu, fw; public bool ok; public float Get(string k) => k == "fe" ? fe : k == "fges" ? fges : k == "fu" ? fu : fw; }

    public readonly List<Point> up = new List<Point>(), down = new List<Point>(), rep = new List<Point>();
    public bool useBadDut;
    public float speed = 3f;
    public bool paused = true, running, finished;
    public string status = "Pronto. Clique em \"Iniciar calibração\".";
    public float pos = -4f, zeroOffset;          // posição da pinola (mm) e giro da luneta
    public int dir = 1;
    public float? nominal;
    public Point? lastRead;
    public int done, total = 1;
    public Result result;
    public event Action Changed;

    Dut dut = Good;
    float phase1, phase2, simDt;

    void Awake() => SelfTest();

    // ---- relógio simulado
    float DutError(float p, int d)
    {
        float e = dut.a1 * Mathf.Sin(2 * Mathf.PI * p + phase1) + dut.a2 * Mathf.Sin(2 * Mathf.PI * p / 12 + phase2) + dut.k * p;
        return d < 0 ? e - dut.h : e;
    }
    public float PlungerTravel => Mathf.Max(0, pos + Preload);
    public float DialValue { get { float p = PlungerTravel; return p > 0 ? p + DutError(p, dir) / 1000f : 0; } }
    static float Gauss() => Mathf.Sqrt(-2 * Mathf.Log(1 - UnityEngine.Random.value)) * Mathf.Cos(2 * Mathf.PI * UnityEngine.Random.value);

    // ---- tempo da simulação
    void Update() { simDt = paused ? 0 : Time.deltaTime * speed; }
    IEnumerator Wait(float s) { float t = 0; while (t < s) { yield return null; t += simDt; } }
    IEnumerator MoveTo(float target, float vel)
    {
        if (target != pos) dir = target > pos ? 1 : -1;
        while (pos != target)
        {
            yield return null;
            float d = target - pos, mv = vel * simDt;
            pos = Mathf.Abs(d) <= mv ? target : pos + Mathf.Sign(d) * mv;
        }
    }

    public void StartCalibration()
    {
        ResetAll();
        dut = useBadDut ? Bad : Good;
        phase1 = UnityEngine.Random.value * Mathf.PI * 2; phase2 = UnityEngine.Random.value * Mathf.PI * 2;
        paused = false; running = true;
        StartCoroutine(Run());
    }
    public void ResetAll()
    {
        StopAllCoroutines();   // também para as corrotinas aninhadas (MoveTo, Wait)
        up.Clear(); down.Clear(); rep.Clear();
        pos = -4; zeroOffset = 0; dir = 1; nominal = null; lastRead = null; done = 0; result = null;
        paused = true; running = false; finished = false;
        status = "Pronto. Clique em \"Iniciar calibração\".";
        Changed?.Invoke();
    }

    IEnumerator ReadPoint(float nom, List<Point> list, string label)
    {
        nominal = nom;
        float pre = nom - (nom - pos) / 5f;    // aproximação de um lado só: 80 % rápido, depois chegada lenta
        status = $"{label}: ponto {nom:0.000} mm\nPosicionamento rápido até 80 % ({pre:0.000} mm)";
        yield return MoveTo(pre, 6);
        status = $"{label}: ponto {nom:0.000} mm\nChegada lenta ao ponto";
        yield return MoveTo(nom, 0.6f);
        yield return Wait(0.35f);
        status = $"{label}: ponto {nom:0.000} mm\nLendo o relógio (câmera, resolução 0,5 µm)";
        yield return Wait(0.3f);
        float reading = Mathf.Round((DialValue - zeroOffset + Gauss() * dut.n / 1000f) * 2000f) / 2000f;
        var p = new Point { nominal = nom, reading = reading, dev = (reading - nom) * 1000f };
        list.Add(p); lastRead = p; done++;
        Changed?.Invoke();
    }

    IEnumerator Run()
    {
        var pts = new List<float>();
        for (int i = 0; i <= Mathf.RoundToInt(Range / Step); i++) pts.Add(i * Step);
        total = pts.Count * 2 + FwCount;

        status = "Aproximando a pinola até tocar o fuso do relógio";
        yield return MoveTo(-0.3f, 5);
        yield return MoveTo(0, 0.6f);
        yield return Wait(0.4f);
        status = "Zerando o relógio (giro da luneta) no início da faixa";
        float z = DialValue;
        for (int k = 1; k <= 25; k++) { zeroOffset = z * k / 25f; yield return Wait(0.04f); }
        foreach (var p in pts) yield return ReadPoint(p, up, "Subida (A)");
        status = "Fim da subida. Passando do último ponto para inverter o sentido";
        yield return MoveTo(Range + 0.3f, 3); yield return Wait(0.4f);
        for (int i = pts.Count - 1; i >= 0; i--) yield return ReadPoint(pts[i], down, "Descida (B)");
        for (int i = 0; i < FwCount; i++)
        {
            status = $"Repetibilidade {i + 1}/{FwCount}: afastando";
            yield return MoveTo(FwPoint + 1, 6);
            yield return ReadPoint(FwPoint, rep, $"Repetibilidade {i + 1}/{FwCount}");
        }
        status = "Recolhendo a pinola";
        yield return MoveTo(-4, 6);
        result = Evaluate(up, down, rep);
        status = "Calibração concluída. Certificado gerado.";
        running = false; finished = true; paused = true;
        Changed?.Invoke();
    }

    public static Result Evaluate(List<Point> up, List<Point> down, List<Point> rep)
    {
        Func<IEnumerable<float>, float> span = a => a.Max() - a.Min();
        var r = new Result
        {
            fe = span(up.Select(p => p.dev)),
            fges = span(up.Concat(down).Select(p => p.dev)),
            fu = up.Max(p => Mathf.Abs(p.dev - down.First(q => Mathf.Approximately(q.nominal, p.nominal)).dev)),
            fw = span(rep.Select(p => p.dev)),
        };
        r.ok = Limits.All(kv => r.Get(kv.Key) <= kv.Value);
        return r;
    }

    static void SelfTest()
    {
        var u = new List<Point> { new Point { nominal = 0, dev = 0 }, new Point { nominal = 1, dev = 4 } };
        var d = new List<Point> { new Point { nominal = 0, dev = -2 }, new Point { nominal = 1, dev = 3 } };
        var w = new List<Point> { new Point { dev = 1 }, new Point { dev = 2.5f } };
        var r = Evaluate(u, d, w);
        Debug.Assert(r.fe == 4 && r.fges == 6 && r.fu == 2 && r.fw == 1.5f && r.ok, "OptimarCalibration.Evaluate falhou");
    }

    public string Csv()
    {
        var ci = System.Globalization.CultureInfo.GetCultureInfo("pt-BR");
        var lines = new List<string> { "nominal_mm;leitura_A_mm;desvio_A_um;leitura_B_mm;desvio_B_um" };
        foreach (var p in up)
        {
            var q = down.First(x => Mathf.Approximately(x.nominal, p.nominal));
            lines.Add(string.Join(";", new[] { p.nominal, p.reading, p.dev, q.reading, q.dev }.Select(v => v.ToString("0.0000", ci))));
        }
        lines.Add(""); lines.Add("caracteristica;medido_um;limite_um");
        foreach (var kv in Limits) lines.Add($"{kv.Key};{result.Get(kv.Key).ToString("0.00", ci)};{kv.Value}");
        return string.Join("\r\n", lines);
    }
}

using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// Tema 8, varianta A: o piațetă noaptea (lună, 4 felinare, lanternă).
public sealed class NightScene : Scene
{
    private const string ToggleLamps = "felinarele: se aprind / se sting pe rând";
    private const string ToggleFlashlight = "lanterna: pornită / oprită";

    private const int LampCount = 4;          // egal cu LAMPS din night.frag
    private const float LampDelay = 0.45f;    // secunde între două felinare
    private const float LampFade = 0.9f;      // durata unei aprinderi / stingeri
    private const float FlashlightFade = 0.5f;

    // Parametrii reglabili ai materialului; se copiază și pe materialul ferestrelor.
    private static readonly string[] ParamNames = { "uMoonStrength", "uSpotAngle", "uKs", "uShininess" };

    private readonly Vector3 _moonPosition = new(-17.0f, 15.0f, -26.0f);

    private Material _night = null!, _windows = null!;
    private readonly List<Material> _lit = new();

    private readonly Vector3[] _lampPosition = new Vector3[LampCount];
    private readonly Tween[] _lampPower = new Tween[LampCount];
    private readonly SceneObject[] _bulb = new SceneObject[LampCount];
    private readonly bool[] _lampStarted = new bool[LampCount];
    private readonly float[] _flickerSpeed = { 1.0f, 1.45f, 0.8f, 1.8f };
    private readonly float[] _flickerPhase = { 0.0f, 1.9f, 3.7f, 5.2f };
    private bool _lampsOn = true;
    private bool _sequenceRunning;
    private float _sequenceTime;

    private Tween _flashlight = null!;
    private bool _flashlightOn = true;

    private float _time;

    public override string Name => "noapte";

    public override IEnumerable<string> ActionNames => new[] { ToggleLamps, ToggleFlashlight };

    public override string Status =>
        $"felinare: {(_lampsOn ? "aprinse" : "stinse")} | lanternă: {(_flashlightOn ? "pornită" : "oprită")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 5.0f, 14.5f);
        CameraTarget = new Vector3(0.0f, 3.0f, -2.0f);
        NormalLength = 0.35f;

        input.Bind(ToggleLamps, Keys.Space);
        input.Bind(ToggleFlashlight, Keys.E);

        // Materialele: același program, valori diferite ale uniformelor.
        _night = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uMoonStrength", 0.0f, 1.5f, 0.5f)
            .Param("uSpotAngle", 5.0f, 60.0f, 24.0f)
            .Param("uKs", 0.0f, 1.5f, 0.5f)
            .Param("uShininess", 1.0f, 128.0f, 24.0f);
        _windows = AddMaterial("ferestre", "phong.vert", "night.frag");
        _lit.Add(_night);
        _lit.Add(_windows);

        SetAll("uAmbient", new Vector3(0.05f, 0.06f, 0.10f));
        SetAll("uMoonDir", Vector3.Normalize(-_moonPosition));
        SetAll("uMoonColor", new Vector3(0.55f, 0.65f, 1.0f));
        SetAll("uLampColor", new Vector3(1.0f, 0.78f, 0.45f));
        _night.Uniforms.Set("uEmission", Vector3.Zero);
        _windows.Uniforms.Set("uEmission", new Vector3(1.0f, 1.0f, 1.0f));

        // Formele
        Mesh floor = AddMesh(Shapes.Quad(26.0f, 26.0f));
        Mesh cube = AddMesh(Shapes.Cube());
        Mesh cylinder = AddMesh(Shapes.Cylinder(0.5f, 1.0f, 24));
        Mesh sphere = AddMesh(Shapes.Sphere(1.0f, 24, 12));
        Mesh bulbMesh = AddMesh(Shapes.Sphere(0.17f, 16, 8));
        Mesh rim = AddMesh(Shapes.Torus(1.6f, 0.13f, 48, 12));
        Mesh roof = AddMesh(NightShapes.Roof());

        // Podeaua și fântâna
        SceneObject ground = AddObject("podea", floor, _night);
        ground.Transform.Rotation = new Vector3(-90.0f, 0.0f, 0.0f);
        ground.Tint = new Color4(0.55f, 0.57f, 0.62f, 1.0f);

        var stone = new Color4(0.62f, 0.64f, 0.68f, 1.0f);
        Place("bazin", cylinder, _night, new Vector3(0.0f, 0.175f, 0.0f), new Vector3(3.2f, 0.35f, 3.2f), stone);
        Place("buza bazinului", rim, _night, new Vector3(0.0f, 0.35f, 0.0f), Vector3.One, stone);
        Place("coloană", cylinder, _night, new Vector3(0.0f, 1.0f, 0.0f), new Vector3(0.35f, 1.3f, 0.35f), stone);
        SceneObject crystal = Place("cristal", cube, _night, new Vector3(0.0f, 2.05f, 0.0f), new Vector3(0.5f, 0.8f, 0.5f),
                                    new Color4(0.55f, 0.75f, 0.95f, 1.0f));
        crystal.Transform.Rotation = new Vector3(0.0f, 0.0f, 45.0f);
        crystal.Spin = new Vector3(0.0f, 45.0f, 0.0f);

        // Casele
        AddHouse("casa 1", new Vector3(-8.0f, 0.0f, -9.0f), 0.0f, new Vector3(5.0f, 3.2f, 3.6f),
                 new Color4(0.75f, 0.68f, 0.58f, 1.0f), new Color4(0.55f, 0.22f, 0.18f, 1.0f), cube, roof);
        AddHouse("casa 2", new Vector3(0.0f, 0.0f, -10.0f), 0.0f, new Vector3(6.0f, 4.3f, 3.6f),
                 new Color4(0.62f, 0.7f, 0.78f, 1.0f), new Color4(0.3f, 0.3f, 0.38f, 1.0f), cube, roof);
        AddHouse("casa 3", new Vector3(8.0f, 0.0f, -9.0f), 0.0f, new Vector3(5.0f, 3.0f, 3.6f),
                 new Color4(0.78f, 0.62f, 0.55f, 1.0f), new Color4(0.45f, 0.3f, 0.2f, 1.0f), cube, roof);
        AddHouse("casa 4", new Vector3(-11.0f, 0.0f, 1.0f), 90.0f, new Vector3(5.0f, 3.2f, 3.6f),
                 new Color4(0.7f, 0.74f, 0.6f, 1.0f), new Color4(0.5f, 0.25f, 0.2f, 1.0f), cube, roof);
        AddHouse("casa 5", new Vector3(11.0f, 0.0f, 1.0f), -90.0f, new Vector3(5.0f, 3.2f, 3.6f),
                 new Color4(0.8f, 0.72f, 0.5f, 1.0f), new Color4(0.35f, 0.3f, 0.3f, 1.0f), cube, roof);

        // Felinarele
        var steel = new Color4(0.12f, 0.13f, 0.15f, 1.0f);
        var lampSpots = new[]
        {
            new Vector2(-4.6f, 3.4f), new Vector2(4.6f, 3.4f), new Vector2(-4.6f, -3.4f), new Vector2(4.6f, -3.4f),
        };
        for (int i = 0; i < LampCount; i++)
        {
            float x = lampSpots[i].X, z = lampSpots[i].Y;
            Place($"stâlp {i + 1}", cylinder, _night, new Vector3(x, 1.65f, z), new Vector3(0.16f, 3.3f, 0.16f), steel);
            Place($"soclu {i + 1}", cylinder, _night, new Vector3(x, 0.175f, z), new Vector3(0.4f, 0.35f, 0.4f), steel);
            Place($"capac {i + 1}", cylinder, _night, new Vector3(x, 3.75f, z), new Vector3(0.5f, 0.06f, 0.5f), steel);

            _lampPosition[i] = new Vector3(x, 3.5f, z);
            _bulb[i] = AddObject($"bec {i + 1}", bulbMesh);   // fără material: desenat fără lumină
            _bulb[i].Transform.Position = _lampPosition[i];
            _bulb[i].ShowNormals = false;

            _lampPower[i] = Tween.Float(1.0f, 1.0f, 1.0f, Easing.EaseInOut);   // pornesc aprinse
            SetAll($"uLampPos[{i}]", _lampPosition[i]);
        }
        _flashlight = Tween.Float(1.0f, 1.0f, 1.0f, Easing.EaseInOut);

        // Băncile
        AddBench("bancă 1", new Vector3(-7.0f, 0.0f, 0.8f), 90.0f, cube);
        AddBench("bancă 2", new Vector3(7.0f, 0.0f, 0.8f), -90.0f, cube);

        // Copacii
        var bark = new Color4(0.32f, 0.22f, 0.14f, 1.0f);
        var leaves = new Color4(0.15f, 0.42f, 0.22f, 1.0f);
        var treeSpots = new[]
        {
            new Vector2(-8.2f, 5.5f), new Vector2(8.2f, 5.5f), new Vector2(-8.2f, -3.8f), new Vector2(8.2f, -3.8f),
        };
        for (int i = 0; i < treeSpots.Length; i++)
        {
            float x = treeSpots[i].X, z = treeSpots[i].Y;
            Place($"trunchi {i + 1}", cylinder, _night, new Vector3(x, 1.2f, z), new Vector3(0.4f, 2.4f, 0.4f), bark);
            Place($"coroană {i + 1}", sphere, _night, new Vector3(x, 3.3f, z), new Vector3(1.7f, 1.9f, 1.7f), leaves);
        }

        // Luna (decor; lumina ei este directională)
        SceneObject moon = AddObject("luna", sphere);
        moon.Transform.Position = _moonPosition;
        moon.Transform.Scale = new Vector3(2.4f);
        moon.Tint = new Color4(0.95f, 0.95f, 0.85f, 1.0f);
        moon.ShowNormals = false;

        SyncParams();
    }

    private SceneObject Place(string name, Mesh mesh, Material material, Vector3 position, Vector3 scale, Color4 tint,
                              SceneObject? parent = null)
    {
        SceneObject obj = AddObject(name, mesh, material);
        obj.Parent = parent;
        obj.Transform.Position = position;
        obj.Transform.Scale = scale;
        obj.Tint = tint;
        return obj;
    }

    /// O casă = un pivot gol (fără scalare) rotit cu yaw + copiii lui. Fața privește spre +Z local.
    private void AddHouse(string name, Vector3 position, float yaw, Vector3 size, Color4 wall, Color4 roofColor,
                          Mesh cube, Mesh roof)
    {
        SceneObject pivot = AddObject(name, (Mesh?)null);
        pivot.Transform.Position = position;
        pivot.Transform.Rotation = new Vector3(0.0f, yaw, 0.0f);

        float w = size.X, h = size.Y, d = size.Z;
        Place($"{name}: corp", cube, _night, new Vector3(0.0f, h / 2.0f, 0.0f), size, wall, pivot);
        Place($"{name}: acoperiș", roof, _night, new Vector3(0.0f, h, 0.0f), new Vector3(w + 0.5f, 1.5f, d + 0.5f), roofColor, pivot);
        Place($"{name}: ușă", cube, _night, new Vector3(0.0f, 0.85f, d / 2.0f + 0.03f), new Vector3(0.8f, 1.7f, 0.1f),
              new Color4(0.28f, 0.17f, 0.1f, 1.0f), pivot);

        var warm = new Color4(1.0f, 0.85f, 0.55f, 1.0f);
        foreach (float side in new[] { -1.0f, 1.0f })
        {
            Place($"{name}: fereastră", cube, _windows, new Vector3(side * w * 0.28f, 1.55f, d / 2.0f + 0.03f),
                  new Vector3(0.75f, 0.85f, 0.1f), warm, pivot);
        }
    }

    private void AddBench(string name, Vector3 position, float yaw, Mesh cube)
    {
        SceneObject pivot = AddObject(name, (Mesh?)null);
        pivot.Transform.Position = position;
        pivot.Transform.Rotation = new Vector3(0.0f, yaw, 0.0f);

        var wood = new Color4(0.45f, 0.3f, 0.18f, 1.0f);
        Place($"{name}: scaun", cube, _night, new Vector3(0.0f, 0.5f, 0.0f), new Vector3(1.7f, 0.1f, 0.55f), wood, pivot);
        Place($"{name}: spătar", cube, _night, new Vector3(0.0f, 0.82f, -0.25f), new Vector3(1.7f, 0.5f, 0.08f), wood, pivot);
        foreach (float side in new[] { -0.7f, 0.7f })
        {
            Place($"{name}: picior", cube, _night, new Vector3(side, 0.25f, 0.0f), new Vector3(0.1f, 0.5f, 0.45f), wood, pivot);
        }
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);   // rotește obiectele cu Spin, cu timpul de joc
        _time += dt;

        // Space: felinarele se aprind / se sting pe rând.
        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            _sequenceRunning = true;
            _sequenceTime = 0.0f;
            Array.Clear(_lampStarted);
            ConsolePanel.PrintMessage($"felinarele: se {(_lampsOn ? "aprind" : "sting")}");
        }

        // E: lanterna se aprinde / se stinge lin.
        if (input.WasPressed(ToggleFlashlight))
        {
            _flashlightOn = !_flashlightOn;
            _flashlight.GoTo(_flashlightOn ? 1.0f : 0.0f, FlashlightFade);
            ConsolePanel.PrintMessage($"lanterna: {(_flashlightOn ? "pornită" : "oprită")}");
        }

        RunLampSequence(dt);
        _flashlight.Update(dt);

        // Felinarele: intensitatea (Tween) × pâlpâirea; becul urmează aceeași intensitate.
        for (int i = 0; i < LampCount; i++)
        {
            _lampPower[i].Update(dt);

            float t = _time * _flickerSpeed[i];
            float flicker = 1.0f + 0.04f * MathF.Sin(6.3f * t + _flickerPhase[i]) + 0.025f * MathF.Sin(17.0f * t + 2.0f * _flickerPhase[i]);
            float power = _lampPower[i].Scalar * flicker;
            SetAll($"uLampPower[{i}]", power);

            float glow = 0.1f + 0.9f * MathF.Min(power, 1.2f);
            _bulb[i].Tint = new Color4(glow, 0.82f * glow, 0.5f * glow, 1.0f);
        }

        // Lanterna: din cameră spre ținta camerei.
        SetAll("uSpotPos", Camera.Position);
        SetAll("uSpotDir", Vector3.Normalize(Camera.Target - Camera.Position));
        SetAll("uSpotPower", _flashlight.Scalar);

        SyncParams();
    }

    private void RunLampSequence(float dt)
    {
        if (!_sequenceRunning) return;

        _sequenceTime += dt;
        bool allStarted = true;
        for (int i = 0; i < LampCount; i++)
        {
            if (_lampStarted[i]) continue;
            if (_sequenceTime >= i * LampDelay)
            {
                _lampStarted[i] = true;
                _lampPower[i].GoTo(_lampsOn ? 1.0f : 0.0f, LampFade);
            }
            else
            {
                allStarted = false;
            }
        }
        if (allStarted) _sequenceRunning = false;
    }

    private void SyncParams()
    {
        foreach (string name in ParamNames)
        {
            _windows.Uniforms.Set(name, _night.Uniforms.Get<float>(name));
        }
    }

    private void SetAll(string name, float value)
    {
        foreach (Material material in _lit) material.Uniforms.Set(name, value);
    }

    private void SetAll(string name, Vector3 value)
    {
        foreach (Material material in _lit) material.Uniforms.Set(name, value);
    }

    public override IEnumerable<string> Describe()
    {
        Vector3 moon = Vector3.Normalize(-_moonPosition);
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Luna           : directională, direcția ({moon.X:0.00}, {moon.Y:0.00}, {moon.Z:0.00}), " +
                     $"intensitate {_night.Uniforms.Get<float>("uMoonStrength"):0.##}";
        for (int i = 0; i < LampCount; i++)
        {
            Vector3 p = _lampPosition[i];
            yield return $"Felinar {i + 1}      : poziția ({p.X:0.0}, {p.Y:0.0}, {p.Z:0.0}), intensitate {_lampPower[i].Scalar:0.00}";
        }
        Vector3 cam = Camera.Position, target = Camera.Target;
        yield return $"Lanterna       : {(_flashlightOn ? "pornită" : "oprită")}, intensitate {_flashlight.Scalar:0.00}, " +
                     $"con {_night.Uniforms.Get<float>("uSpotAngle"):0.#}°, din ({cam.X:0.0}, {cam.Y:0.0}, {cam.Z:0.0}) " +
                     $"spre ({target.X:0.0}, {target.Y:0.0}, {target.Z:0.0})";
    }
}
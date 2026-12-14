// Varianta A: o scenă de noapte (piațetă cu lună, 4 felinare cu pâlpâire și aprindere secvențială, lanternă spot și ferestre luminate)
using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

public sealed class NightSquareScene : Scene
{
    private const string ToggleLamps = "felinare: aprindere / stingere pe rând (Tween)";
    private const string ToggleFlashlight = "lanternă: pornită / oprită (Tween)";
    private const string ToggleFlicker = "pâlpâire felinare: pornită / oprită";

    private const int LampCount = 4;

    private Material _nightMat = null!;
    private Material _windowMat = null!;

    private readonly Vector3[] _lampPositions =
    {
        new(-3.8f, 2.75f, -3.2f),
        new( 3.8f, 2.75f, -3.2f),
        new(-3.8f, 2.75f,  3.2f),
        new( 3.8f, 2.75f,  3.2f),
    };

    private readonly Tween[] _lampTweens = new Tween[LampCount];
    private readonly SceneObject[] _lampBulbs = new SceneObject[LampCount];
    private readonly float[] _currentLampPower = new float[LampCount];
    private bool _lampsOn = true;
    private bool _flicker = true;

    private Tween _spotTween = null!;
    private bool _flashlightOn = true;

    private float _elapsed;

    public override string Name => "tema: piațetă nocturnă (Var. A)";

    public override IEnumerable<string> ActionNames => new[]
    {
        ToggleLamps,
        ToggleFlashlight,
        ToggleFlicker,
    };

    public override string Status =>
        $"felinare: {(_lampsOn ? "pornite" : "oprite")} | lanternă: {(_flashlightOn ? "pornită" : "oprită")} | pâlpâire: {(_flicker ? "da" : "nu")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 5.2f, 10.5f);
        CameraTarget = new Vector3(0.0f, 1.3f, 0.0f);

        input.Bind(ToggleLamps, Keys.Space);
        input.Bind(ToggleFlashlight, Keys.E);
        input.Bind(ToggleFlicker, Keys.C);

        // Materialul principal al scenei (folosește Shaders/night.frag)
        _nightMat = AddMaterial("noapte", "phong.vert", "night.frag")
            .Param("uKs", 0.0f, 1.5f, 0.55f)
            .Param("uShininess", 2.0f, 128.0f, 24.0f)
            .Param("uMoonStrength", 0.0f, 1.0f, 0.30f)
            .Param("uSpotAngle", 8.0f, 35.0f, 18.0f);

        // Materialul ferestrelor luminate (bonus: emisie proprie, fără lumină externă)
        _windowMat = AddMaterial("ferestre", "basic.vert", "basic.frag");

        // --- Forme geometrice -------------------------------------------------------------------
        Mesh groundMesh = AddMesh(Shapes.Quad(18.0f, 18.0f));
        Mesh cubeMesh = AddMesh(Shapes.Cube());
        Mesh cylinderMesh = AddMesh(Shapes.Cylinder(0.08f, 2.7f, 16));
        Mesh sphereMesh = AddMesh(Shapes.Sphere(0.18f, 20, 12));
        Mesh torusMesh = AddMesh(Shapes.Torus(0.95f, 0.25f, 36, 18));
        Mesh waveMesh = AddMesh(Shapes.HeightField(2.2f, 20, (x, z) =>
            0.08f * MathF.Sin(4.0f * x) * MathF.Cos(4.0f * z)));

        // --- Pavajul piațetei -------------------------------------------------------------------
        SceneObject plaza = AddObject("pavaj piațetă", groundMesh, _nightMat);
        plaza.Transform.Rotation = new Vector3(-90.0f, 0.0f, 0.0f);
        plaza.Tint = new Color4(0.32f, 0.34f, 0.38f, 1.0f);
        plaza.ShowNormals = false;

        // --- Fântână centrală (obiecte scalate neuniform pentru verificarea uNormalMatrix) ----
        SceneObject basin = AddObject("bazin fântână", torusMesh, _nightMat);
        basin.Transform.Position = new Vector3(0.0f, 0.25f, 0.0f);
        basin.Transform.Scale = new Vector3(1.35f, 0.7f, 1.35f);   // scalare NEUNIFORMĂ
        basin.Tint = new Color4(0.52f, 0.54f, 0.58f, 1.0f);

        SceneObject waterSurface = AddObject("apă fântână", waveMesh, _nightMat);
        waterSurface.Transform.Position = new Vector3(0.0f, 0.28f, 0.0f);
        waterSurface.Tint = new Color4(0.16f, 0.38f, 0.56f, 1.0f);

        SceneObject fountainPillar = AddObject("coloană fântână", sphereMesh, _nightMat);
        fountainPillar.Transform.Position = new Vector3(0.0f, 0.75f, 0.0f);
        fountainPillar.Transform.Scale = new Vector3(1.4f, 3.2f, 1.4f);    // scalare NEUNIFORMĂ (elipsoid alungit)
        fountainPillar.Tint = new Color4(0.65f, 0.67f, 0.72f, 1.0f);

        SceneObject fountainTop = AddObject("ornament rotativ", torusMesh, _nightMat);
        fountainTop.Transform.Position = new Vector3(0.0f, 1.55f, 0.0f);
        fountainTop.Transform.Scale = new Vector3(0.45f, 0.45f, 0.45f);
        fountainTop.Spin = new Vector3(0.0f, 35.0f, 0.0f);
        fountainTop.Tint = new Color4(0.85f, 0.72f, 0.42f, 1.0f);

        // --- Clădiri din jurul piațetei + ferestre luminate (bonus) -----------------------------
        AddBuilding("clădire vest", new Vector3(-6.4f, 1.8f, -1.5f), new Vector3(2.4f, 3.6f, 5.2f),
                    new Color4(0.45f, 0.36f, 0.32f, 1.0f), cubeMesh, windowOffsetX: 1.22f);

        AddBuilding("clădire est", new Vector3(6.4f, 2.1f, 0.8f), new Vector3(2.4f, 4.2f, 5.6f),
                    new Color4(0.35f, 0.38f, 0.46f, 1.0f), cubeMesh, windowOffsetX: -1.22f);

        AddBuilding("clădire nord", new Vector3(0.0f, 1.6f, -6.5f), new Vector3(6.8f, 3.2f, 2.2f),
                    new Color4(0.42f, 0.40f, 0.35f, 1.0f), cubeMesh, windowOffsetZ: 1.12f);

        // --- Cele 4 felinare (stâlpi + becuri fără iluminare + Tween-uri pe intensitate) --------
        for (int i = 0; i < LampCount; i++)
        {
            Vector3 pos = _lampPositions[i];

            SceneObject post = AddObject($"stâlp felinar {i + 1}", cylinderMesh, _nightMat);
            post.Transform.Position = new Vector3(pos.X, 1.35f, pos.Z);
            post.Tint = new Color4(0.18f, 0.20f, 0.24f, 1.0f);

            SceneObject basePedestal = AddObject($"bază felinar {i + 1}", cubeMesh, _nightMat);
            basePedestal.Transform.Position = new Vector3(pos.X, 0.15f, pos.Z);
            basePedestal.Transform.Scale = new Vector3(0.32f, 0.30f, 0.32f);
            basePedestal.Tint = new Color4(0.22f, 0.24f, 0.28f, 1.0f);

            // Becul: desenat fără iluminare (Basic), luminozitatea urmărește intensitatea felinarului
            SceneObject bulb = AddObject($"bec felinar {i + 1}", sphereMesh);
            bulb.Transform.Position = pos;
            bulb.ShowNormals = false;
            _lampBulbs[i] = bulb;

            _lampTweens[i] = Tween.Float(1.0f, 1.0f, 0.6f, Easing.EaseInOut);
            _currentLampPower[i] = 1.0f;
        }

        // --- Lanterna legată de cameră (Tween pe putere) ----------------------------------------
        _spotTween = Tween.Float(1.0f, 1.0f, 0.45f, Easing.EaseInOut);
    }

    private void AddBuilding(string name, Vector3 pos, Vector3 scale, Color4 tint, Mesh cubeMesh,
                             float windowOffsetX = 0.0f, float windowOffsetZ = 0.0f)
    {
        SceneObject building = AddObject(name, cubeMesh, _nightMat);
        building.Transform.Position = pos;
        building.Transform.Scale = scale;
        building.Tint = tint;

        // Două rânduri de ferestre luminate pe fațada orientată spre piațetă
        for (int row = 0; row < 2; row++)
        {
            for (int col = -1; col <= 1; col += 2)
            {
                SceneObject win = AddObject($"{name} fereastră", cubeMesh, _windowMat);
                win.ShowNormals = false;
                float wy = 1.1f + row * 1.15f;
                if (MathF.Abs(windowOffsetX) > 0.01f)
                {
                    win.Transform.Position = new Vector3(pos.X + windowOffsetX, wy, pos.Z + col * 1.15f);
                    win.Transform.Scale = new Vector3(0.06f, 0.55f, 0.65f);
                }
                else
                {
                    win.Transform.Position = new Vector3(pos.X + col * 1.45f, wy, pos.Z + windowOffsetZ);
                    win.Transform.Scale = new Vector3(0.75f, 0.55f, 0.06f);
                }
                bool warm = (row + (col > 0 ? 1 : 0)) % 2 == 0;
                win.Tint = warm
                    ? new Color4(1.0f, 0.84f, 0.45f, 1.0f)
                    : new Color4(0.95f, 0.72f, 0.35f, 1.0f);
            }
        }
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);
        _elapsed += dt;

        // Tasta Space: aprinde sau stinge felinarele pe rând, cu durate decalate (Tween)
        if (input.WasPressed(ToggleLamps))
        {
            _lampsOn = !_lampsOn;
            float target = _lampsOn ? 1.0f : 0.0f;
            for (int i = 0; i < LampCount; i++)
            {
                _lampTweens[i].GoTo(target, 0.45f + i * 0.45f);
            }
            ConsolePanel.PrintMessage($"felinare: se {(_lampsOn ? "aprind" : "sting")} pe rând");
        }

        // Tasta E: aprinde sau stinge lin lanterna (Tween)
        if (input.WasPressed(ToggleFlashlight))
        {
            _flashlightOn = !_flashlightOn;
            _spotTween.GoTo(_flashlightOn ? 1.0f : 0.0f, 0.4f);
            ConsolePanel.PrintMessage($"lanternă: {(_flashlightOn ? "pornită" : "oprită")}");
        }

        // Tasta C: activează / dezactivează pâlpâirea felinarelor
        if (input.WasPressed(ToggleFlicker))
        {
            _flicker = !_flicker;
            ConsolePanel.PrintMessage($"pâlpâire felinare: {(_flicker ? "pornită" : "oprită")}");
        }

        _spotTween.Update(dt);

        for (int i = 0; i < LampCount; i++)
        {
            _lampTweens[i].Update(dt);
            float basePower = _lampTweens[i].Scalar;

            // Bonus: pâlpâire ușoară, fiecare felinar în alt ritm (folosind timpul de joc _elapsed)
            float flickerWave = 1.0f;
            if (_flicker && basePower > 0.01f)
            {
                float freq1 = 5.3f + i * 1.7f;
                float freq2 = 11.7f + i * 2.3f;
                flickerWave = 1.0f + 0.06f * MathF.Sin(_elapsed * freq1 + i * 1.9f)
                                   + 0.03f * MathF.Cos(_elapsed * freq2);
            }

            float power = MathF.Max(0.0f, basePower * flickerWave);
            _currentLampPower[i] = power;

            // Culoarea și luminozitatea becului urmăresc intensitatea felinarului
            float glow = 0.12f + 0.88f * MathF.Min(power, 1.15f);
            _lampBulbs[i].Tint = new Color4(1.0f * glow, 0.82f * glow, 0.45f * glow, 1.0f);
        }
    }

    public override void SetFrameUniforms(UniformSet frame)
    {
        // 1. Lumina ambientală slabă și luna (lumină direcțională albăstruie)
        frame.Set("uAmbient", new Vector3(0.035f, 0.045f, 0.085f));
        frame.Set("uMoonDir", Vector3.Normalize(new Vector3(-0.45f, -1.0f, -0.35f)));
        frame.Set("uMoonColor", new Vector3(0.55f, 0.70f, 1.0f));

        // 2. Cele 4 felinare (tablouri de uniforme în GLSL)
        frame.Set("uLampColor", new Vector3(1.0f, 0.78f, 0.42f));
        for (int i = 0; i < LampCount; i++)
        {
            frame.Set($"uLampPos[{i}]", _lampPositions[i]);
            frame.Set($"uLampPower[{i}]", _currentLampPower[i]);
        }

        // 3. Lanterna (spot light legată de cameră: Position -> Target)
        Vector3 spotDir = Vector3.Normalize(Camera.Target - Camera.Position);
        frame.Set("uSpotPos", Camera.Position);
        frame.Set("uSpotDir", spotDir);
        frame.Set("uSpotPower", _spotTween.Scalar);
    }

    public override IEnumerable<string> Describe()
    {
        yield return $"Obiecte        : {Objects.Count}   materiale: {Materials.Count}";
        yield return $"Felinare       : {(_lampsOn ? "pornite" : "oprite")} (pâlpâire: {(_flicker ? "da" : "nu")}), " +
                     $"puteri = [{string.Join(", ", _currentLampPower.Select(p => p.ToString("0.00")))}]";
        yield return $"Lanternă       : {(_flashlightOn ? "pornită" : "oprită")} (putere = {_spotTween.Scalar:0.00}), " +
                     $"poziție ({Camera.Position.X:0.0}, {Camera.Position.Y:0.0}, {Camera.Position.Z:0.0})";
    }
}

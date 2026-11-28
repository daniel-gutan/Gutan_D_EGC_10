using OpenTK.Mathematics;
using OpenTK.Windowing.GraphicsLibraryFramework;

namespace Egc;

/// <summary>
/// Tema 8 – Varianta B: Bara de viață și scutul.
///  - Bara de viață (healthbar.frag) cu colțuri rotunjite, segmente, culoare dependentă de valoare,
///    pulsație sub 25%, urmă (ghost health) și flash la lovitură.
///  - Scutul (shield.frag): sferă transparentă cu benzi de energie animate în jurul personajului (cub),
///    pornită / oprită lin cu Space; când scutul e activ, loviturile fac mai puțin rău și scutul clipește.
///  - Bonus: bara de viață este așezată deasupra personajului și îl urmărește (ierarhie părinte-copil).
/// </summary>
public sealed class HealthShieldScene : Scene
{
    private const string ActionHit = "lovitură (-15% viață / -5% cu scut)";
    private const string ActionHeal = "vindecare (+20% viață)";
    private const string ActionToggleShield = "scut pornit / oprit";
    private const string ActionMoveLeft = "personaj stânga";
    private const string ActionMoveRight = "personaj dreapta";

    private Material _barMaterial = null!;
    private Material _shieldMaterial = null!;
    private SceneObject _character = null!;
    private SceneObject _shield = null!;
    private SceneObject _healthBar = null!;

    private float _health = 1.0f;
    private float _ghostHealth = 1.0f;
    private float _ghostDelay;
    private float _barFlash;
    private float _shieldFlash;

    private bool _shieldActive = true;
    private Tween _healthTween = null!;
    private Tween _shieldTween = null!;

    public override string Name => "tema B: viață și scut";

    public override IEnumerable<string> ActionNames => new[]
    {
        ActionToggleShield,
        ActionHit,
        ActionHeal,
        ActionMoveLeft,
        ActionMoveRight,
    };

    public override string Status =>
        $"viață: {_health * 100f:F0}% | scut: {(_shieldActive ? "PORNIT" : "oprit")}";

    protected override void Load(Input input)
    {
        CameraPosition = new Vector3(0.0f, 3.0f, 8.5f);
        CameraTarget = new Vector3(0.0f, 1.5f, 0.0f);

        input.Bind(ActionToggleShield, Keys.Space);
        input.Bind(ActionHit, Keys.K, Keys.X);
        input.Bind(ActionHeal, Keys.V, Keys.E);
        input.Bind(ActionMoveLeft, Keys.A);
        input.Bind(ActionMoveRight, Keys.D);

        // Forme
        Mesh grid = AddMesh(Shapes.Grid(10, 1.0f, new Color4(0.30f, 0.33f, 0.38f, 1.0f)));
        Mesh cube = AddMesh(Shapes.ShadedCube());
        Mesh sphere = AddMesh(Shapes.ShadedSphere(1.25f, 48, 24));
        const float barWidth = 2.6f;
        const float barHeight = 0.42f;
        Mesh barQuad = AddMesh(Shapes.Quad(barWidth, barHeight));

        AddObject("podea", grid);

        // Material bara de viata (transparent pentru colturile rotunjite)
        _barMaterial = AddMaterial("bara_viata", "procedural.vert", "healthbar.frag")
            .Param("uSegments", 1, 20, 10);
        _barMaterial.Transparent = true;
        _barMaterial.Uniforms.Set("uHealth", _health);
        _barMaterial.Uniforms.Set("uGhostHealth", _ghostHealth);
        _barMaterial.Uniforms.Set("uFlash", 0.0f);
        _barMaterial.Uniforms.Set("uAspect", barWidth / barHeight);

        // Material scut energetic (transparent)
        _shieldMaterial = AddMaterial("scut", "procedural.vert", "shield.frag")
            .Param("uBandFreq", 1.0f, 10.0f, 3.5f)
            .Param("uShieldSpeed", 0.0f, 5.0f, 1.2f);
        _shieldMaterial.Transparent = true;
        _shieldMaterial.Uniforms.Set("uShieldAlpha", 1.0f);
        _shieldMaterial.Uniforms.Set("uFlash", 0.0f);
        _shieldMaterial.Uniforms.Set("uShieldColor", new Vector3(0.20f, 0.75f, 1.0f));

        // Personajul (cub) - radacina ierarhiei
        _character = AddObject("personaj", cube);
        _character.Transform.Position = new Vector3(0.0f, 1.2f, 0.0f);
        _character.Transform.Scale = new Vector3(1.1f);
        _character.Tint = new Color4(0.35f, 0.55f, 0.85f, 1.0f);

        // Scutul: copil al personajului, il inconjoara
        _shield = AddObject("scut", sphere, _shieldMaterial);
        _shield.Parent = _character;

        // Bonus: Bara de viata atasata deasupra personajului (copil in ierarhie)
        _healthBar = AddObject("bara_viata", barQuad, _barMaterial);
        _healthBar.Parent = _character;
        _healthBar.Transform.Position = new Vector3(0.0f, 1.75f, 0.0f);

        // Tween-uri pentru tranzitii line
        _healthTween = Tween.Float(_health, _health, 0.35f, Easing.EaseOut);
        _shieldTween = Tween.Float(1.0f, 1.0f, 0.45f, Easing.EaseInOut);
    }

    public override void Update(float dt, Input input)
    {
        base.Update(dt, input);

        // Miscare stanga-dreapta a personajului (pentru a demonstra ierarhia cu scutul si bara)
        float move = input.Axis(ActionMoveLeft, ActionMoveRight);
        if (move != 0.0f)
        {
            Vector3 pos = _character.Transform.Position;
            pos.X = Math.Clamp(pos.X + move * 3.5f * dt, -4.5f, 4.5f);
            _character.Transform.Position = pos;
        }

        // Pornire / oprire scut cu Space (Tween)
        if (input.WasPressed(ActionToggleShield))
        {
            _shieldActive = !_shieldActive;
            _shieldTween.GoTo(_shieldActive ? 1.0f : 0.0f, 0.45f);
            ConsolePanel.PrintMessage($"scut: {(_shieldActive ? "pornit" : "oprit")}");
        }

        // Lovitura (K sau X)
        if (input.WasPressed(ActionHit))
        {
            float damage = _shieldActive ? 0.05f : 0.16f;
            float targetHealth = Math.Clamp(_health - damage, 0.0f, 1.0f);
            if (targetHealth < _health)
            {
                // Urma ramane la valoarea anterioara timp de 0.45 s inainte sa scada
                _ghostDelay = 0.45f;
            }
            _health = targetHealth;
            _healthTween.GoTo(_health, 0.30f);

            _barFlash = 1.0f;
            if (_shieldActive) _shieldFlash = 1.0f;
        }

        // Vindecare (V sau E)
        if (input.WasPressed(ActionHeal))
        {
            _health = Math.Clamp(_health + 0.20f, 0.0f, 1.0f);
            _healthTween.GoTo(_health, 0.35f);
            if (_ghostHealth < _health) _ghostHealth = _health;
        }

        // Actualizare tween-uri
        _healthTween.Update(dt);
        _shieldTween.Update(dt);

        float currentSmoothHealth = _healthTween.Scalar;
        if (_ghostHealth < currentSmoothHealth)
        {
            _ghostHealth = currentSmoothHealth;
        }
        else if (_ghostDelay > 0.0f)
        {
            _ghostDelay -= dt;
        }
        else
        {
            _ghostHealth = MathF.Max(currentSmoothHealth, _ghostHealth - 0.55f * dt);
        }

        // Scadere exponentiala a flash-ului la lovitura: uFlash *= exp(-k * dt)
        float decay = MathF.Exp(-9.0f * dt);
        _barFlash *= decay;
        _shieldFlash *= decay;

        // Trimitere uniforme catre shadere
        _barMaterial.Uniforms.Set("uHealth", currentSmoothHealth);
        _barMaterial.Uniforms.Set("uGhostHealth", _ghostHealth);
        _barMaterial.Uniforms.Set("uFlash", _barFlash);

        float shieldAlpha = _shieldTween.Scalar;
        _shield.Visible = shieldAlpha > 0.001f;
        _shieldMaterial.Uniforms.Set("uShieldAlpha", shieldAlpha);
        _shieldMaterial.Uniforms.Set("uFlash", _shieldFlash);
    }

    public override IEnumerable<string> Describe()
    {
        foreach (string line in base.Describe()) yield return line;
        yield return $"Viață curentă  : {_health * 100f:F0}% (urmă: {_ghostHealth * 100f:F0}%)";
        yield return $"Scut energetic : {(_shieldActive ? "pornit" : "oprit")}";
    }
}

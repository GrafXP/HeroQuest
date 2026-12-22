using Godot;
using HeroQuest.Audio;
using HeroQuest.Core;
using HeroQuest.World;

namespace HeroQuest.Player;

/// <summary>
/// Everything around the satchel: which tools the hero owns, eating, what a remedy does for a while, and the
/// moment in which something new is held up into the light.
/// </summary>
public partial class PlayerController
{
    private const float BiteOne = 13f / 30f, BiteTwo = 24f / 30f, Swallow = 33f / 30f, EatLength = 40f / 30f;

    /// <summary>Seconds without fatigue, and seconds in which nothing in the ground notices the hero.</summary>
    public float Tireless { get; private set; }
    public float Unseen { get; private set; }
    /// <summary>Hearts that are still to come back, one every three seconds.</summary>
    public int Mending { get; private set; }
    /// <summary>What is being eaten, or "".</summary>
    public string Eating { get; private set; } = "";
    /// <summary>What is being held up, or "".</summary>
    public string Beheld { get; private set; } = "";
    public float BeheldFor => Current == State.Find ? _stateTime : 0f;

    private Node3D _morsel, _wonder;
    private Camera3D _eye;
    private Transform3D _eyeFrom;
    private float _mend, _breathBefore, _eyeBack;
    private bool _swallowed;

    private static bool Owns(int weapon) => Satchel.Has(Arsenal.All[weapon].Id.ToString().ToLowerInvariant());

    // ---- eating ---------------------------------------------------------------------------------
    /// <summary>Starts to eat. The hands are busy for more than a second, and a blow interrupts it.</summary>
    public bool Eat(string id)
    {
        if (id == "" || Satchel.Count(id) == 0 || !HandsFree || Current == State.Aim || _handling != Handling.None) return false;
        if (!Useful(id))
        {
            Remark("Not now. I am well.");
            return false;
        }
        if (Current == State.Block) SetState(State.Move);
        Eating = id;
        _swallowed = false;
        Handle(Handling.Eat, "Eat", .12f);
        _animator.SetGearStowed(true);
        _morsel = ItemModels.Make(id);
        _animator.Hold(_morsel);
        return true;
    }

    /// <summary>Whether it would do anything at the moment.</summary>
    public bool Useful(string id)
    {
        var item = Items.Of(id);
        return item.Hearts + item.Mending > 0 && Hearts < MaxHearts || item.Breath > 0f && Stamina < MaxStamina - 1f || item.Tireless > 0f || item.Unseen > 0f;
    }

    private void TickEating(float t, float dt)
    {
        foreach (float bite in new[] { BiteOne, BiteTwo })
            if (t >= bite && t - dt < bite)
            {
                Say("eat");
                if (bite == BiteTwo) _morsel.Scale = Vector3.One * .6f;
            }
        if (!_swallowed && t >= Swallow)
        {
            _swallowed = true;
            _morsel?.QueueFree();
            _morsel = null;
            if (Satchel.Remove(Eating)) Digest(Eating);
        }
        if (t >= EatLength) EndHandling();
    }

    /// <summary>What it does, at once or for a while. The satchel calls this too when there is no danger around.</summary>
    public void Digest(string id)
    {
        var item = Items.Of(id);
        Heal(item.Hearts);
        Stamina = Mathf.Min(MaxStamina, Stamina + item.Breath);
        if (item.Breath > 0f) Exhausted = false;
        if (item.Mending > 0) (Mending, _mend) = (item.Mending, 1.2f);
        Tireless = Mathf.Max(Tireless, item.Tireless);
        Unseen = Mathf.Max(Unseen, item.Unseen);
        Sfx.Ui("heart");
    }

    private void StopEating()
    {
        if (Eating == "") return;
        Eating = "";
        _morsel?.QueueFree();
        _morsel = null;
        _animator.SetGearStowed(Current is State.Climb or State.ClimbJump or State.Mantle or State.Glide or State.Find or State.Rest);
    }

    private void TickSatchel(float dt)
    {
        if (Current is State.Dead) (Tireless, Unseen, Mending) = (0f, 0f, 0);
        Tireless = Mathf.Max(0f, Tireless - dt);
        Unseen = Mathf.Max(0f, Unseen - dt);
        if (Mending > 0 && (_mend -= dt) <= 0f)
        {
            _mend = 3f;
            Mending--;
            if (Hearts < MaxHearts) Sfx.Ui("heart", -4f);
            Heal(1);
        }
        if (_eye != null && Current != State.Find) LookBack(dt);
        // A gamepad has one button for using and eating. What stands in front of the hero comes first.
        bool uses = Offered != null && Input.IsActionJustPressed(GameInput.Use);
        if (!uses && Input.IsActionJustPressed(GameInput.Eat)) Eat(Satchel.Quick);
    }

    // ---- finding ----------------------------------------------------------------------------------
    /// <summary>Puts something new into the satchel and holds it up for everyone to see.</summary>
    public void Find(string id)
    {
        if (Current is State.Dead or State.Viewer) return;
        Satchel.Add(id);
        switch (id)
        {
            case "heart_vessel":
                GameState.BonusHearts++;
                MaxHearts++;
                Heal(MaxHearts);
                break;
            case "breath_vessel":
                GameState.BonusStamina += 20f;
                MaxStamina += 20f;
                break;
        }
        SetLock(null);
        CutHandling();
        SetState(State.Find);
        Beheld = id;
        Velocity = Vector3.Zero;
        _facingYaw = _camera.Yaw + Mathf.Pi;
        _animator.Play("Behold", .16f, 1f, true);
        Music.Sting("treasure");
        _wonder?.QueueFree();
        _visual.AddChild(_wonder = new Node3D { Position = new Vector3(0, 1.94f, -.12f), Scale = Vector3.One * .01f });
        _wonder.AddChild(ItemModels.Make(id, true));
        Dungeon.VaultKit.Light(_wonder, Vector3.Up * .5f, new Color("ffe2a1"), 5f, 1.8f);

        // A camera of its own, in front of the hero. It starts where the other one is.
        _eyeFrom = _camera.Camera.GlobalTransform;
        if (_eye == null)
        {
            _eye = new Camera3D { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, Near = .05f, Far = _camera.Camera.Far };
            AddChild(_eye);
        }
        (_eye.GlobalTransform, _eye.Fov) = (_eyeFrom, _camera.Camera.Fov);
        _eye.MakeCurrent();
        _eyeBack = 0f;
    }

    private void TickFind(float dt)
    {
        _invulnerable = .4f;
        ApplyGravity(dt);
        MoveBody(dt, true);
        float grow = Mathf.SmoothStep(.25f, .62f, _stateTime);
        _wonder.Scale = Vector3.One * Mathf.Max(.01f, grow);
        _wonder.Rotation = new Vector3(0, .5f * Mathf.Sin(_stateTime * 1.1f) + (1f - grow) * 5f, 0);
        var head = GlobalPosition + Vector3.Up * 1.72f;
        var side = Facing.Cross(Vector3.Up);
        var spot = GlobalPosition + Facing * 2.75f + side * .55f + Vector3.Up * 1.45f;
        // Never through a wall.
        var hit = GetWorld3D().DirectSpaceState.IntersectRay(PhysicsRayQueryParameters3D.Create(head, spot, Combat.Layers.World, new() { GetRid() }));
        if (hit.Count > 0) spot = head.Lerp((Vector3)hit["position"], .85f);
        // Leave headroom for a long haft or a wing turning towards the lens.
        float lift = Beheld switch { "spear" => .75f, "greatsword" => .52f, "glider" => .42f, "bow" => .25f, _ => 0f };
        var goal = new Transform3D(Basis.Identity, spot).LookingAt(head + side * .1f + Vector3.Up * lift);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, _stateTime / .6f));
        _eye.GlobalTransform = _eyeFrom.InterpolateWith(goal, t);
        _eye.Fov = Mathf.Lerp(_camera.Camera.Fov, 50f + lift * 15f, t);
        if (_stateTime < 1.1f) return;
        bool on = Input.IsActionJustPressed(GameInput.Use) || Input.IsActionJustPressed(GameInput.Attack) || Input.IsActionJustPressed(GameInput.Jump) || Input.IsActionJustPressed(GameInput.Roll);
        if (!on) return;
        (_attackBuffer, _jumpBuffer, _rollBuffer) = (0f, 0f, 0f);
        _wonder.QueueFree();
        _wonder = null;
        Beheld = "";
        SetState(State.Move);
        _eyeFrom = _eye.GlobalTransform;
    }

    private void LookBack(float dt)
    {
        _eyeBack += dt / .45f;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, _eyeBack));
        _eye.GlobalTransform = _eyeFrom.InterpolateWith(_camera.Camera.GlobalTransform, t);
        _eye.Fov = Mathf.Lerp(50f, _camera.Camera.Fov, t);
        if (_eyeBack < 1f) return;
        _camera.Camera.MakeCurrent();
        _eye.QueueFree();
        _eye = null;
    }

    /// <summary>The satchel changes the weapon while the game stands still.</summary>
    public void Take(int weapon)
    {
        if (!Owns(weapon) || _thrown != null) return;
        CutHandling();
        if (Current is State.Block or State.Aim) SetState(State.Move);
        if (!Arsenal.All[weapon].Shield) StowTorch();
        _weapon = GameState.Weapon = weapon;
        WeaponChanges++;
        _drawn = true;
        ShowWeapon();
    }
}

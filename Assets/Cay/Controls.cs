using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Contact = UnityEngine.InputSystem.EnhancedTouch.Touch;
namespace Cay
{
    public partial class CayGame
    {
        bool rebase, directionButton;
        void OnEnable() => EnhancedTouchSupport.Enable();
        void OnDisable()
        {
            if (duel != null && duel.VictorySequence) Time.timeScale = 1;
            CancelPress();
            EnhancedTouchSupport.Disable();
        }

        void ReadInput()
        {
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame) { Back(); return; }
            // Enhanced Touch preserves contacts that both start and finish between frames.
            foreach (var touch in Contact.activeTouches)
            {
                int id = touch.touchId;
                Vector2 at = u.Point(touch.screenPosition);
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    if (id == pointer || id == trigger) CancelPress();
                    continue;
                }
                if (touch.began) Press(id, at);
                if (touch.inProgress) Drag(id, at);
                if (touch.ended) Release(id, at);
            }
            if (mouse != null)
            {
                Vector2 v = u.Point(mouse.position.ReadValue());
                if (page == Page.Campaign && !contractsOpen && pointer < 0 && mouse.scroll.ReadValue().y != 0)
                    ScrollOperations(-Mathf.Sign(mouse.scroll.ReadValue().y));
                if (mouse.leftButton.wasPressedThisFrame) Press(10000, v);
                if (mouse.leftButton.isPressed) Drag(10000, v);
                if (mouse.leftButton.wasReleasedThisFrame) Release(10000, v);
                if (mouse.rightButton.wasPressedThisFrame) scoped = false;
            }
            if (page != Page.Match || keys == null) return;
            if (keys.spaceKey.wasPressedThisFrame) { if (scoped) Shoot(); else Scope(); }
            float axis = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1 : 0) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1 : 0);
            if (duel.phase == Phase.Attack && scoped)
            {
                float dy = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1 : 0) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1 : 0);
                if (axis != 0 || dy != 0 || keys.spaceKey.isPressed) still = 0;
                Aim(new Vector2(axis, dy) * Time.deltaTime * 2.7f);
            }
            else if (pointer < 0) move = axis;
        }
        void Scope()
        {
            if (page != Page.Match || duel.phase != Phase.Attack) return;
            scoped = true; still = 0; fx.Sfx("bolt", .3f);
        }
        void Shoot()
        {
            if (!scoped) return; still = 0;
            if (zoom > .65f) duel.Shoot(aim + Vector2.up * kick);
        }
        void Aim(Vector2 delta)
        {
            aim += delta * p.aim; aim.x = Mathf.Clamp(aim.x, -5.5f, 5.5f); aim.y = Mathf.Clamp(aim.y, .13f, 3);
        }
        public void Press(int id, Vector2 at)
        {
            if (Mathf.Abs(at.x - u.Center) > u.frame.width / (2 * u.scale) || at.y < 0 || at.y > H) return;
            if (page == Page.Match && scoped && FireArea.Contains(at) && trigger < 0)
            {
                trigger = id; Shoot(); return;
            }
            if (pointer >= 0) return;
            pointer = id; rebase = false; last = start = at; held = u.Find(at); distance = downTime = 0; downTime = Time.unscaledTime; entering = false;
            if (page == Page.Campaign && !contractsOpen) BeginScroll(at);
            if (held != null) { held.down = true; return; }
            if (page != Page.Match) return;
            if (duel.phase == Phase.Attack && !scoped) { Scope(); entering = true; }
            else if (duel.phase == Phase.Hide || duel.phase == Phase.Defense)
            {
                directionButton = at.y > H - (u.Wide ? 92 : 150) && (!u.Wide || at.x < 180 || at.x > u.W - 180);
                move = directionButton ? (at.x > u.Center ? 1 : -1) : 0;
            }
        }
        public void Drag(int id, Vector2 at)
        {
            if (id != pointer) return;
            if (rebase)
            {
                rebase = false; start = last = at;
                if (!scoped)
                {
                    distance = 0;
                    if (!directionButton && move != 0)
                        start.x -= Mathf.Sign(move) * Mathf.Lerp(2, 23, Mathf.Abs(move)) / u.shortScale;
                }
                return;
            }
            Vector2 delta = (at - last) * u.shortScale; distance += delta.magnitude; last = at;
            if (page == Page.Campaign && !contractsOpen && DragOperations(at)) return;
            if (held != null) { held.down = held.bounds.Contains(at); return; }
            if (page != Page.Match) return;
            if (scoped) Aim(new Vector2(delta.x, -delta.y) * .012f);
            else if (duel.phase == Phase.Hide || duel.phase == Phase.Defense)
            {
                if (directionButton && Mathf.Abs(at.x - start.x) * u.shortScale < 12) return;
                directionButton = false;
                // A floating origin bounds the distance to reverse after a long swipe.
                float dx = (at.x - start.x) * u.shortScale;
                if (Mathf.Abs(dx) > 23) start.x = at.x - Mathf.Sign(dx) * 23 / u.shortScale;
                move = Mathf.Sign(dx) * Mathf.InverseLerp(2, 23, Mathf.Abs(dx));
            }
        }
        public void Release(int id, Vector2 at)
        {
            if (trigger == id) { trigger = -1; still = 0; return; }
            if (pointer != id) return;
            Drag(id, at); if (page == Page.Campaign && !contractsOpen) EndScroll(); pointer = -1; move = 0; still = 0;
            if (held != null)
            {
                var button = held; held = null; button.down = false;
                if (button.bounds.Contains(at)) { fx.Tap(); button.act(); }
                return;
            }
            if (page == Page.Match && scoped && (entering ? Time.unscaledTime - downTime >= .24f : distance < 8)) Shoot();
        }
    }
}

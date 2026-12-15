using UnityEngine;
using UnityEngine.InputSystem;

namespace NurseShift
{
    /// <summary>
    /// Third-person charge nurse: WASD + mouse, Shift brisk walk, V first person.
    /// Owns the main camera while walking (sphere-cast collision against walls).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public Camera cam;
        public bool inputLocked = true;
        public bool controlsCamera;
        public Interactable focus;
        public float yaw = 180f, pitch = 14f;
        public bool firstPerson;

        CharacterController cc;
        Transform body;
        float vy, dist = 2.4f, camDist = 2.4f, bob;
        Vector3 lookAt; bool hasLookAt;
        Renderer[] renderers;
        CharacterAnimator anim;

        public void Init(Camera c, Staff me)
        {
            cam = c;
            cc = GetComponent<CharacterController>();
            cc.radius = 0.3f;
            cc.height = 1.75f;
            cc.center = new Vector3(0, 0.9f, 0);
            cc.stepOffset = 0.25f;
            cc.slopeLimit = 30f;
            gameObject.layer = Layers.Player;
            var ch = CharacterFactory.Create(transform, me.femaleHair, me.skin, CharacterFactory.Outfit.Scrubs, me.scrub, me.femaleHair ? "Hair_Buns" : "Hair_SimpleParted", Palette.Hair, 1.75f);
            if (ch) { body = ch.transform; anim = CharacterAnimator.Attach(ch); anim?.Play("Idle_Loop", 0.01f); }
            else body = NurseBody.Build(transform, me.scrub, me.skin, me.femaleHair, true);
            renderers = body.GetComponentsInChildren<Renderer>();
            Door.Movers.Add(transform);
        }

        public void ReplaceBody(Transform newBody)
        {
            if (body) Destroy(body.gameObject);
            body = newBody;
            renderers = body.GetComponentsInChildren<Renderer>();
        }

        public Transform Body => body;
        public bool Moving { get; private set; }
        public float Speed { get; private set; }

        public void Teleport(Vector3 p, float facing)
        {
            cc.enabled = false;
            transform.position = p;
            cc.enabled = true;
            yaw = facing;
            transform.rotation = Quaternion.Euler(0, facing, 0);
        }

        public void LookAtPoint(Vector3 p) { lookAt = p; hasLookAt = true; }
        public void ClearLookAt() { hasLookAt = false; }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            Vector3 move = Vector3.zero;
            bool brisk = false;
            if (!inputLocked && kb != null)
            {
                if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
                {
                    var d = mouse.delta.ReadValue();
                    yaw += d.x * 0.12f;
                    pitch = Mathf.Clamp(pitch - d.y * 0.1f, -22f, 50f);
                }
                float h = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1 : 0) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1 : 0);
                float v = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1 : 0) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1 : 0);
                var rot = Quaternion.Euler(0, yaw, 0);
                move = rot * new Vector3(h, 0, v);
                if (move.sqrMagnitude > 1) move.Normalize();
                brisk = kb.leftShiftKey.isPressed;
                if (kb.vKey.wasPressedThisFrame) firstPerson = !firstPerson;
            }
            float speed = brisk ? 3.8f : 2.1f;
            Speed = Mathf.Lerp(Speed, move.magnitude * speed, Time.deltaTime * 10f);
            Moving = move.sqrMagnitude > 0.01f;
            vy = cc.isGrounded ? -1f : vy - 9.8f * Time.deltaTime;
            if (cc.enabled) cc.Move((move * speed + Vector3.up * vy) * Time.deltaTime);

            // body faces where you walk (or the thing you work on)
            Vector3 face = Moving ? move : (hasLookAt ? lookAt - transform.position : Vector3.zero);
            face.y = 0;
            if (firstPerson && !inputLocked) face = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            if (face.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(face), Time.deltaTime * 10f);

            if (anim)
            {
                if (Speed > 2.6f) { anim.Play("Jog_Fwd_Loop", 0.2f); anim.speed = Speed / 3.4f; }
                else if (Speed > 0.25f) { anim.Play("Walk_Loop", 0.2f); anim.speed = Mathf.Max(0.6f, Speed / 1.4f); }
                else if (hasLookAt && inputLocked) { anim.Play("Idle_Talking_Loop", 0.3f); anim.speed = 1f; }
                else { anim.Play("Idle_Loop", 0.3f); anim.speed = 1f; }
            }
            else if (body)
            {
                bob += Time.deltaTime * Speed * 2.6f;
                body.localPosition = new Vector3(0, Moving ? Mathf.Abs(Mathf.Sin(bob)) * 0.035f : 0, 0);
                body.localRotation = Quaternion.Euler(hasLookAt && !Moving && inputLocked ? 8f : 0, 0, Moving ? Mathf.Sin(bob) * 2.5f : 0);
            }

            if (!inputLocked) focus = FindFocus();
            else focus = null;
        }

        Interactable FindFocus()
        {
            Interactable best = null;
            float bestScore = float.MaxValue;
            var head = transform.position + Vector3.up * 1.5f;
            var fwd = cam ? cam.transform.forward : transform.forward;
            fwd.y = 0; fwd.Normalize();
            foreach (var it in Interactable.All)
            {
                if (it == null || !it.isActiveAndEnabled) continue;
                var p = it.Point;
                var d = p - transform.position; d.y = 0;
                float dist2 = d.magnitude;
                if (dist2 > it.range) continue;
                float ang = dist2 < 0.35f ? 0f : Vector3.Angle(fwd, d);
                if (ang > 65f) continue;
                // no using things through walls
                var toP = p - head;
                if (Physics.Raycast(head, toP.normalized, out var hit, toP.magnitude - 0.15f, Layers.CameraMask, QueryTriggerInteraction.Ignore)) continue;
                if (it.Prompt == null) continue;
                float score = ang / 65f + dist2 / it.range * 0.6f;
                if (score < bestScore) { bestScore = score; best = it; }
            }
            return best;
        }

        void LateUpdate()
        {
            if (!controlsCamera || cam == null) return;
            var room = WardLayout.RoomAt(transform.position);
            float want = room.HasValue && room.Value.small ? 1.8f : 2.5f;
            dist = Mathf.Lerp(dist, want, Time.deltaTime * 2f);

            var rot = Quaternion.Euler(pitch, yaw, 0);
            var pivot = transform.position + Vector3.up * 1.55f;
            if (firstPerson)
            {
                cam.transform.position = transform.position + Vector3.up * 1.62f + (Quaternion.Euler(0, yaw, 0) * Vector3.forward) * 0.12f;
                cam.transform.rotation = rot;
                SetBodyVisible(false);
                return;
            }
            var shoulder = rot * new Vector3(0.38f, 0.12f, 0);
            var start = pivot;
            var desired = pivot + shoulder - rot * Vector3.forward * dist;
            var dir = desired - start;
            float len = dir.magnitude;
            float allowed = len;
            if (Physics.SphereCast(start, 0.2f, dir.normalized, out var hit, len, Layers.CameraMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.05f, hit.distance);
            camDist = allowed < camDist ? allowed : Mathf.Lerp(camDist, allowed, Time.deltaTime * 4f);
            cam.transform.position = start + dir.normalized * camDist;
            cam.transform.rotation = rot;
            SetBodyVisible(camDist > 0.95f);
        }

        bool visible = true;
        void SetBodyVisible(bool v)
        {
            if (v == visible || renderers == null) return;
            visible = v;
            foreach (var r in renderers) if (r) r.enabled = v;
        }

        void OnDestroy() { Door.Movers.Remove(transform); }
    }
}

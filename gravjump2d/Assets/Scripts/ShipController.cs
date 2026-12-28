using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GravJump
{
    /// <summary>
    /// Arcade flight for the player ship: W/S thrust and retro-thrust, A/D turn, R to respawn.
    /// Gravity comes from <see cref="GravityBody"/>, so the ship coasts on real orbits between burns.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(GravityBody))]
    public class ShipController : MonoBehaviour
    {
        [Header("Thrust")]
        [Tooltip("Forward acceleration, units per second squared.")]
        public float thrust = 50f;

        [Tooltip("Retro-thrust acceleration used to brake.")]
        public float reverseThrust = 30f;

        [Tooltip("Speed cap, units per second.")]
        public float maxSpeed = 120f;

        [Header("Turning")]
        [Tooltip("Target turn rate in degrees per second.")]
        public float turnSpeed = 200f;

        [Tooltip("How fast the turn rate is reached, degrees per second squared.")]
        public float turnAcceleration = 1200f;

        [Header("Visuals")]
        [Tooltip("Object shown while the engine burns.")]
        public GameObject engineGlow;

        [Header("Safety")]
        [Tooltip("Respawn when the ship gets this far from the origin.")]
        public float maxDistanceFromOrigin = 4000f;

        Rigidbody2D body;
        Vector2 startPosition;
        float startRotation;
        bool isThrusting;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            startPosition = body.position;
            startRotation = body.rotation;
        }

        void FixedUpdate()
        {
            float turn = 0f;
            bool brake = false;
            isThrusting = false;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                turn = (keyboard.aKey.isPressed ? 1f : 0f) - (keyboard.dKey.isPressed ? 1f : 0f);
                isThrusting = keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed;
                brake = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
                if (keyboard.rKey.wasPressedThisFrame) Respawn();
            }
#else
            turn = -Input.GetAxisRaw("Horizontal");
            isThrusting = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            if (Input.GetKeyDown(KeyCode.R)) Respawn();
#endif

            body.angularVelocity = Mathf.MoveTowards(
                body.angularVelocity,
                turn * turnSpeed,
                turnAcceleration * Time.fixedDeltaTime);

            if (isThrusting)
                body.AddForce(transform.up * (thrust * body.mass));

            if (brake && body.linearVelocity.sqrMagnitude > 0.04f)
                body.AddForce(-body.linearVelocity.normalized * (reverseThrust * body.mass));

            if (body.linearVelocity.magnitude > maxSpeed)
                body.linearVelocity = body.linearVelocity.normalized * maxSpeed;

            if (engineGlow != null && engineGlow.activeSelf != isThrusting)
                engineGlow.SetActive(isThrusting);

            if (transform.position.magnitude > maxDistanceFromOrigin)
                Respawn();
        }

        public void Respawn()
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = startPosition;
            body.rotation = startRotation;
        }
    }
}

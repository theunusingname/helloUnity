using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace GravJump
{
    /// <summary>
    /// Arcade flight for the player ship: W/S thrust and retro-thrust, A/D turn, R to respawn.
    /// Gamepad: left stick steers toward a world-space direction, left trigger gives analog thrust.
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

        [Header("Gamepad")]
        [Tooltip("Left stick magnitude below which the stick is ignored.")]
        [Range(0f, 0.9f)]
        public float gamepadStickDeadzone = 0.2f;

        [Tooltip("How strongly the ship turns toward the stick direction, per degree of error.")]
        public float gamepadTurnResponse = 10f;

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
            float thrustPower = 0f;
            bool brake = false;
            bool hasGamepadDirection = false;
            float gamepadTargetAngle = 0f;
            float gamepadTurnScale = 1f;
            isThrusting = false;

#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                turn = (keyboard.aKey.isPressed ? 1f : 0f) - (keyboard.dKey.isPressed ? 1f : 0f);
                thrustPower = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) ? 1f : 0f;
                brake = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
                if (keyboard.rKey.wasPressedThisFrame) Respawn();
            }

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                Vector2 stick = gamepad.leftStick.ReadValue();
                float stickMagnitude = stick.magnitude;
                if (stickMagnitude > gamepadStickDeadzone)
                {
                    hasGamepadDirection = true;
                    // Ship sprite faces +Y, so subtract 90 degrees from the stick angle.
                    gamepadTargetAngle = Mathf.Atan2(stick.y, stick.x) * Mathf.Rad2Deg - 90f;
                    gamepadTurnScale = Mathf.Lerp(0.35f, 1f,
                        Mathf.InverseLerp(gamepadStickDeadzone, 1f, stickMagnitude));
                }

                float trigger = Mathf.Clamp01(gamepad.leftTrigger.ReadValue());
                thrustPower = Mathf.Max(thrustPower, trigger);

                if (gamepad.startButton.wasPressedThisFrame) Respawn();
            }
#else
            turn = -Input.GetAxisRaw("Horizontal");
            thrustPower = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) ? 1f : 0f;
            brake = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
            if (Input.GetKeyDown(KeyCode.R)) Respawn();
#endif

            if (hasGamepadDirection)
            {
                float delta = Mathf.DeltaAngle(body.rotation, gamepadTargetAngle);
                float maxRate = turnSpeed * gamepadTurnScale;
                float desiredRate = Mathf.Clamp(delta * gamepadTurnResponse, -maxRate, maxRate);
                body.angularVelocity = Mathf.MoveTowards(
                    body.angularVelocity,
                    desiredRate,
                    turnAcceleration * Time.fixedDeltaTime);
            }
            else
            {
                body.angularVelocity = Mathf.MoveTowards(
                    body.angularVelocity,
                    turn * turnSpeed,
                    turnAcceleration * Time.fixedDeltaTime);
            }

            isThrusting = thrustPower > 0.05f;
            if (isThrusting)
                body.AddForce(transform.up * (thrust * thrustPower * body.mass));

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

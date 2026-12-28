using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerController : MonoBehaviour
{
    public float throttlePower = 30f;
    public float brakePower = 20f;
    public float boostMultiplier = 2f;
    public float rotationSpeed = 80f;
    public float maxSpeed = 100f; // Отсечка по максимальной скорости
    public Transform centralBody; // Ссылка на центральное тело для орбиты

    private Rigidbody rb;

    // Input values
    private float throttleInput;
    private float brakeInput;
    private Vector2 rightStickInput;
    private Vector2 leftStickInput;
    private bool boostInput;
    private bool strafeInput; // для маневра

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Update()
    {
        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            throttleInput = gamepad.rightTrigger.ReadValue();
            brakeInput = gamepad.leftTrigger.ReadValue();
            rightStickInput = gamepad.rightStick.ReadValue();
            leftStickInput = gamepad.leftStick.ReadValue();
            boostInput = gamepad.buttonSouth.isPressed; // Кнопка "A" / "X" (ускорение)
            strafeInput = gamepad.buttonWest.isPressed; // Кнопка "X" / "□" (манёвр, пример)

            // Стабилизация орбиты при нажатии на левый стик
            if (gamepad.leftStickButton.isPressed)
            {
                StabilizeOrbit();
            }
        }
    }

    void FixedUpdate()
    {
        // Усиление ускорения при boost
        float currentThrottle = throttleInput;
        if (boostInput)
            currentThrottle *= boostMultiplier;

        // Движение вперёд/назад
        float thrust = (currentThrottle - brakeInput) * throttlePower;
        rb.AddForce(transform.forward * thrust);

        // Рысканье
        float yaw = leftStickInput.x * rotationSpeed * Time.fixedDeltaTime;
        // Тангаж и крен
        float pitch = rightStickInput.y * rotationSpeed * Time.fixedDeltaTime;
        float roll = rightStickInput.x * rotationSpeed * Time.fixedDeltaTime;

        rb.AddRelativeTorque(new Vector3(pitch, yaw, -roll));

        // Отсечка по максимальной скорости
        rb.linearVelocity = Vector3.ClampMagnitude(rb.linearVelocity, maxSpeed);

        // Пример: манёвр влево/вправо (strafe) по кнопке
        if (strafeInput)
            rb.AddForce(transform.right * throttlePower, ForceMode.Impulse); // Манёвр вправо
    }

    void StabilizeOrbit()
    {
        if (centralBody == null)
        {
            Debug.LogWarning("Центральное тело не задано для стабилизации орбиты!");
            return;
        }

        // Вектор к центральному телу
        Vector3 toCenter = centralBody.position - transform.position;
        float distance = toCenter.magnitude; // Радиус орбиты

        // Нормализованный вектор направления к центру
        Vector3 directionToCenter = toCenter.normalized;

        // Рассчитываем орбитальную скорость на текущем радиусе
        float orbitalSpeed = Mathf.Sqrt(WorldController.GravityConst * (centralBody.GetComponent<Rigidbody>().mass + rb.mass) / distance);

        // Скорость должна быть перпендикулярна вектору к центру
        Vector3 targetVelocity = Vector3.Cross(directionToCenter, Vector3.up).normalized * orbitalSpeed;

        // Плавное изменение скорости
        Vector3 velocityDelta = targetVelocity - rb.linearVelocity;
        Vector3 correctionForce = velocityDelta.normalized * throttlePower * Time.fixedDeltaTime;
        // Учитываем, чтобы не применять силу больше, чем разница в скорости
        if (correctionForce.magnitude > velocityDelta.magnitude)
        {
            correctionForce = velocityDelta;
        }

        // Применяем корректирующую силу
        rb.AddForce(correctionForce, ForceMode.VelocityChange);

        Debug.Log($"Стабилизация орбиты: текущая скорость {rb.linearVelocity.magnitude:F2}, целевая скорость {targetVelocity.magnitude:F2}");
    }
}
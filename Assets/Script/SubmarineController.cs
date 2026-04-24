using UnityEngine;
using UnityEngine.UI;
using System.Collections;

[RequireComponent(typeof(CharacterController))]
public class SubmarineController : MonoBehaviour
{
    [Header("References")]
    public Transform submarineBody;
    public Transform cameraTransform;
    public CharacterController subCharacterController;
    public Camera playerCamera;

    [Header("Wake Up Sequence (ฉากตื่นนอน)")]
    public bool playWakeUpOnStart = true;  // เปิดโหมดตื่นนอนตอนเริ่มเกม
    public Image blackFadeScreen;          // ลากภาพจอดำมาใส่
    public float wakeUpDuration = 5.0f;    // ใช้เวลาตื่นกี่วินาที

    [Header("Story Integration")]
    public DialogPlayer dialogSystem;
    private bool hasStartedMission = false;

    [Header("Driving System")]
    public Transform drivingSeatPoint;
    public GameObject drivePromptUI;

    [Header("Driving Look Limits")]
    public float maxLookUpAndDown = 40f;
    public float maxLookLeftAndRight = 70f;

    [Header("Freelook Limits (หันมองผี)")]
    public float freeLookLimitX = 140f;
    public float freeLookLimitY = 60f;
    private float freeLookX = 0f;
    private float freeLookY = 0f;

    [Header("Player Settings (Walking)")]
    public float walkSpeed = 2.0f;
    public float mouseSensitivity = 60.0f;
    public float normalFOV = 60f;

    [Header("Submarine Settings (Driving)")]
    public float subMoveSpeed = 3.0f;
    public float subTurnSpeed = 15.0f;
    public float subDrag = 1.5f;
    public float hoverHeight = 3.0f;

    [Header("Falling & Slope Settings")]
    public float groundCheckDistance = 7.0f;
    public float maxSlopeAngle = 45f;
    public float gravityForce = 15.0f;

    [Header("Submarine Headlight")]
    public Light subHeadlight;
    public AudioSource flashlightClickSound;
    public KeyCode flashlightKey = KeyCode.F;
    private bool isFlashlightOn = false;

    [Header("Interaction")]
    public float interactDistance = 3.0f;

    [Header("Sonar Sweep Settings")]
    public float maxSonarDistance = 80.0f;
    public float sonarExpandSpeed = 25.0f;
    public float sonarCooldown = 5.0f;

    [Header("System Status")]
    public bool hasPower = true;
    public bool isDriving = false;

    [Header("Sonar Setup")]
    public GameObject scannerPrefab;
    public AudioSource sonarAudio;
    public SonarRadarUI radarUI;

    [Header("Camera Zoom Settings")]
    public float zoomFOV = 25f;
    public float zoomSpeed = 10f;

    [Header("Tutorial System (Repair)")]
    public GameObject weldingToolInHand;
    public Slider repairProgressBar;
    public float repairSpeed = 20f;
    public float repairFOV = 40f;

    private CharacterController playerController;
    private bool isTransitioning = false;
    private bool isWakingUp = false; // ตัวแปรเช็คว่ากำลังตื่นอยู่ไหม

    private float xRotation = 0f;
    private float drivingYRotation = 0f;

    private Vector3 currentSubVelocity;
    private float nextSonarTime = 0f;
    private float currentSonarRadius = 0f;
    private bool isSonarActive = false;

    private bool hasWeldingTool = false;
    private float currentRepairProgress = 0f;
    private bool isRepairing = false;

    void Start()
    {
        playerController = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Shader.SetGlobalFloat("_SonarRadius", -50f);

        if (weldingToolInHand != null) weldingToolInHand.SetActive(false);
        if (repairProgressBar != null) repairProgressBar.gameObject.SetActive(false);
        if (drivePromptUI != null) drivePromptUI.SetActive(false);

        if (subHeadlight != null) isFlashlightOn = subHeadlight.enabled;

        // เริ่มฉากตื่นนอน
        if (playWakeUpOnStart)
        {
            StartCoroutine(WakeUpRoutine());
        }
    }

    void Update()
    {
        // ถ้ากำลังตื่น หรือกำลังเปลี่ยนที่นั่ง จะขยับตัวไม่ได้
        if (isTransitioning || isWakingUp) return;

        HandleMouseLook();
        HandleInteraction();
        HandleCameraFOV();
        HandleFlashlight();

        if (isDriving && hasPower)
        {
            HandleSubmarineMovement();

            if (Time.time >= nextSonarTime)
            {
                FireSonar();
                nextSonarTime = Time.time + sonarCooldown;
            }
        }
        else if (!isDriving)
        {
            HandlePlayerWalking();
        }

        if (isSonarActive)
        {
            currentSonarRadius += sonarExpandSpeed * Time.deltaTime;
            Shader.SetGlobalFloat("_SonarRadius", currentSonarRadius);
            Shader.SetGlobalVector("_SonarCenter", submarineBody.position);

            if (currentSonarRadius > maxSonarDistance)
            {
                isSonarActive = false;
                Shader.SetGlobalFloat("_SonarRadius", -50f);
            }
        }
    }

    // === 🎬 ระบบตื่นนอนจากความตาย (Wake Up Sequence) ===
    IEnumerator WakeUpRoutine()
    {
        isWakingUp = true;

        if (blackFadeScreen != null)
        {
            blackFadeScreen.gameObject.SetActive(true);
            blackFadeScreen.color = new Color(0, 0, 0, 1); // เริ่มจากจอดำมืดมิด
        }

        // จับกล้องกดลงพื้น (ฟีลสลบหน้าทิ่มพื้น)
        xRotation = 60f;
        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);

        float elapsed = 0f;

        while (elapsed < wakeUpDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / wakeUpDuration;

            // 1. ภาพค่อยๆ ชัดขึ้น (Fade from Black)
            if (blackFadeScreen != null)
            {
                float alpha = Mathf.Lerp(1f, 0f, t);
                blackFadeScreen.color = new Color(0, 0, 0, alpha);
            }

            // 2. ค่อยๆ เงยหน้าขึ้นมา
            xRotation = Mathf.Lerp(60f, 0f, t);

            // 3. อาการเวียนหัว (กล้องส่ายซ้ายขวาตามคลื่น Sine Wave)
            // ยิ่งเวลาผ่านไป อาการส่ายจะยิ่งลดลง (Lerp จาก 5 ไป 0)
            float dizzyIntensity = Mathf.Lerp(5f, 0f, t);
            float dizzyZ = Mathf.Sin(Time.time * 4f) * dizzyIntensity;
            float dizzyY = Mathf.Cos(Time.time * 3f) * (dizzyIntensity * 0.5f);

            cameraTransform.localRotation = Quaternion.Euler(xRotation, dizzyY, dizzyZ);

            yield return null;
        }

        // รีเซ็ตค่ากล้องให้กลับมาตั้งตรง 100%
        cameraTransform.localRotation = Quaternion.Euler(0f, 0f, 0f);
        xRotation = 0f;

        if (blackFadeScreen != null) blackFadeScreen.gameObject.SetActive(false);

        isWakingUp = false; // ปลดล็อคให้ผู้เล่นเริ่มขยับได้
    }

    // ... (ฟังก์ชันอื่นๆ คงเดิมทั้งหมด) ...

    void HandleFlashlight()
    {
        if (Input.GetKeyDown(flashlightKey) && hasPower)
        {
            isFlashlightOn = !isFlashlightOn;
            if (subHeadlight != null) subHeadlight.enabled = isFlashlightOn;
            if (flashlightClickSound != null) flashlightClickSound.Play();
        }
        else if (!hasPower && isFlashlightOn)
        {
            isFlashlightOn = false;
            if (subHeadlight != null) subHeadlight.enabled = false;
        }
    }

    void HandleMouseLook()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        if (isDriving)
        {
            if (Input.GetMouseButton(0))
            {
                freeLookX += mouseX;
                freeLookY -= mouseY;
                freeLookX = Mathf.Clamp(freeLookX, -freeLookLimitX, freeLookLimitX);
                freeLookY = Mathf.Clamp(freeLookY, -freeLookLimitY, freeLookLimitY);

                cameraTransform.localRotation = Quaternion.Euler(xRotation + freeLookY, drivingYRotation + freeLookX, 0f);
            }
            else
            {
                freeLookX = Mathf.Lerp(freeLookX, 0f, Time.deltaTime * 10f);
                freeLookY = Mathf.Lerp(freeLookY, 0f, Time.deltaTime * 10f);

                xRotation -= mouseY;
                xRotation = Mathf.Clamp(xRotation, -maxLookUpAndDown, maxLookUpAndDown);
                drivingYRotation += mouseX;
                drivingYRotation = Mathf.Clamp(drivingYRotation, -maxLookLeftAndRight, maxLookLeftAndRight);

                cameraTransform.localRotation = Quaternion.Euler(xRotation + freeLookY, drivingYRotation + freeLookX, 0f);
            }
        }
        else
        {
            xRotation -= mouseY;
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            transform.Rotate(Vector3.up * mouseX);
        }
    }

    void HandleInteraction()
    {
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        RaycastHit hit;

        isRepairing = false;
        if (drivePromptUI != null) drivePromptUI.SetActive(false);

        if (Physics.Raycast(ray, out hit, interactDistance))
        {
            if (hit.collider.CompareTag("Console"))
            {
                if (drivePromptUI != null) drivePromptUI.SetActive(true);

                if (Input.GetKeyDown(KeyCode.E))
                {
                    if (!isDriving) StartCoroutine(EnterDrivingMode());
                    else
                    {
                        isDriving = false;
                        drivingYRotation = 0f;
                        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
                    }
                }
            }
            else if (hit.collider.CompareTag("Tool") && !isDriving)
            {
                if (Input.GetKeyDown(KeyCode.E))
                {
                    hasWeldingTool = true;
                    if (weldingToolInHand != null) weldingToolInHand.SetActive(true);
                    Destroy(hit.collider.gameObject);
                }
            }
            else if (hit.collider.CompareTag("Leak") && !isDriving)
            {
                if (hasWeldingTool && Input.GetMouseButton(0))
                {
                    isRepairing = true;
                    RepairLeak(hit.collider.gameObject);
                }
            }
        }

        if (repairProgressBar != null)
        {
            repairProgressBar.gameObject.SetActive(isRepairing);
            if (isRepairing) repairProgressBar.value = currentRepairProgress;
        }
    }

    IEnumerator EnterDrivingMode()
    {
        isTransitioning = true;
        if (drivePromptUI != null) drivePromptUI.SetActive(false);

        float elapsed = 0;
        float duration = 0.5f;
        Vector3 startPos = transform.position;
        Quaternion startRot = transform.rotation;
        Quaternion startCamRot = cameraTransform.localRotation;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            if (drivingSeatPoint != null)
            {
                transform.position = Vector3.Lerp(startPos, drivingSeatPoint.position, t);
                transform.rotation = Quaternion.Slerp(startRot, drivingSeatPoint.rotation, t);
            }
            cameraTransform.localRotation = Quaternion.Slerp(startCamRot, Quaternion.identity, t);
            yield return null;
        }

        isDriving = true;
        isTransitioning = false;

        // === 🎙️ เริ่มบทพูดเมื่อนั่งลงครั้งแรกตามเนื้อเรื่อง ===
        if (!hasStartedMission && dialogSystem != null)
        {
            hasStartedMission = true;
            // สั่งเล่น Slot 0 (เจ้าหน้าที่บรีฟงาน)
            dialogSystem.PlaySequence(new int[] { 0, 1, 2, 3, 4 });

            // หมายเหตุ: ถ้าคุณอยากให้พูดโต้ตอบกัน (Slot 1, 2) 
            // แนะนำให้ใส่ Script ที่รอให้ Slot แรกจบแล้วเรียก Slot ต่อไปครับ
        }
    }

    void RepairLeak(GameObject leakObject)
    {
        currentRepairProgress += repairSpeed * Time.deltaTime;
        if (currentRepairProgress >= 100f)
        {
            currentRepairProgress = 0f;
            isRepairing = false;
            if (repairProgressBar != null) repairProgressBar.gameObject.SetActive(false);
            Destroy(leakObject);
            hasWeldingTool = false;
            if (weldingToolInHand != null) weldingToolInHand.SetActive(false);
        }
    }

    void HandlePlayerWalking()
    {
        if (isRepairing) return;
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");
        Vector3 move = transform.right * x + transform.forward * z;
        move.y = -9.81f;
        if (playerController != null) playerController.Move(move * walkSpeed * Time.deltaTime);
    }

    void HandleSubmarineMovement()
    {
        float move = Input.GetAxis("Vertical");
        float turn = Input.GetAxis("Horizontal");

        submarineBody.Rotate(Vector3.up, turn * subTurnSpeed * Time.deltaTime);

        Vector3 moveDirection = submarineBody.forward;
        float yVelocity = 0f;
        RaycastHit hit;
        int layerMask = ~LayerMask.GetMask("Ignore Raycast");

        bool hasGround = Physics.Raycast(submarineBody.position, Vector3.down, out hit, groundCheckDistance, layerMask);
        float slopeAngle = hasGround ? Vector3.Angle(hit.normal, Vector3.up) : 90f;

        if (hasGround && slopeAngle <= maxSlopeAngle)
        {
            moveDirection = Vector3.ProjectOnPlane(submarineBody.forward, hit.normal).normalized;

            float targetY = hit.point.y + hoverHeight;
            float heightDifference = targetY - submarineBody.position.y;
            yVelocity = heightDifference * 5f;

            Vector3 groundForward = Vector3.Cross(submarineBody.right, hit.normal);
            Quaternion targetRotation = Quaternion.LookRotation(groundForward, hit.normal);
            submarineBody.rotation = Quaternion.Slerp(submarineBody.rotation, targetRotation, Time.deltaTime * 10f);
        }
        else
        {
            yVelocity = -gravityForce;

            Quaternion flatRotation = Quaternion.Euler(0, submarineBody.eulerAngles.y, 0);
            submarineBody.rotation = Quaternion.Slerp(submarineBody.rotation, flatRotation, Time.deltaTime * 2f);

            moveDirection = submarineBody.forward;
        }

        Vector3 targetVelocity = moveDirection * (move * subMoveSpeed);
        targetVelocity.y = yVelocity;

        currentSubVelocity = Vector3.Lerp(currentSubVelocity, targetVelocity, subDrag * Time.deltaTime);

        if (subCharacterController != null)
        {
            subCharacterController.Move(currentSubVelocity * Time.deltaTime);
        }
    }

    void FireSonar()
    {
        if (scannerPrefab != null)
        {
            Instantiate(scannerPrefab, submarineBody.position, Quaternion.identity);
            if (sonarAudio != null) sonarAudio.Play();
            if (radarUI != null) radarUI.PingRadar();
            isSonarActive = true;
            currentSonarRadius = 0f;
        }
    }

    void HandleCameraFOV()
    {
        if (playerCamera != null)
        {
            float targetFOV = normalFOV;
            if (isRepairing) targetFOV = repairFOV;
            else if (isDriving && Input.GetMouseButton(1)) targetFOV = zoomFOV;
            playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, zoomSpeed * Time.deltaTime);
        }
    }
}
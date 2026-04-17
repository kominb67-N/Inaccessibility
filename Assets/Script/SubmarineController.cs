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

    [Header("Driving System")]
    public Transform drivingSeatPoint;
    public GameObject drivePromptUI;

    [Header("Driving Look Limits")]
    public float maxLookUpAndDown = 40f;
    public float maxLookLeftAndRight = 70f;

    [Header("Player Settings (Walking)")]
    public float walkSpeed = 2.0f;
    public float mouseSensitivity = 60.0f;
    public float normalFOV = 60f;

    [Header("Submarine Settings (Driving)")]
    public float subMoveSpeed = 3.0f;
    public float subTurnSpeed = 15.0f;
    public float subDrag = 1.5f;
    public float hoverHeight = 3.0f;
    public float hoverSmoothness = 2.0f;

    // === ระบบไฟหน้าเรือ (Fixed Flashlight) ===
    [Header("Submarine Headlight")]
    public Light subHeadlight;              // ลากไฟหน้าเรือที่ติดกับ submarineBody มาใส่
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
    private bool isDriving = false;
    private bool isTransitioning = false;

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

        // ตั้งค่าไฟหน้าตอนเริ่มเกม
        if (subHeadlight != null)
        {
            isFlashlightOn = subHeadlight.enabled;
        }
    }

    void Update()
    {
        if (isTransitioning) return;

        HandleMouseLook();
        HandleInteraction();
        HandleCameraFOV();
        HandleFlashlight(); // คุมไฟหน้าเรือ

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

    void HandleFlashlight()
    {
        if (Input.GetKeyDown(flashlightKey) && hasPower)
        {
            isFlashlightOn = !isFlashlightOn;

            if (subHeadlight != null)
            {
                subHeadlight.enabled = isFlashlightOn;
            }

            if (flashlightClickSound != null)
            {
                flashlightClickSound.Play();
            }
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

        xRotation -= mouseY;

        if (isDriving)
        {
            xRotation = Mathf.Clamp(xRotation, -maxLookUpAndDown, maxLookUpAndDown);
            drivingYRotation += mouseX;
            drivingYRotation = Mathf.Clamp(drivingYRotation, -maxLookLeftAndRight, maxLookLeftAndRight);

            // ตอนขับ: หมุนแค่กล้อง (คอ) ตัวละครไม่หมุนตาม
            cameraTransform.localRotation = Quaternion.Euler(xRotation, drivingYRotation, 0f);
        }
        else
        {
            xRotation = Mathf.Clamp(xRotation, -80f, 80f);
            cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            // ตอนเดิน: หมุนตัวละครตามเมาส์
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
                    if (!isDriving)
                    {
                        StartCoroutine(EnterDrivingMode());
                    }
                    else
                    {
                        isDriving = false;
                        drivingYRotation = 0f;
                        cameraTransform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
                        Debug.Log("Driving Mode: OFF");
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
                if (hasWeldingTool)
                {
                    if (Input.GetMouseButton(0))
                    {
                        isRepairing = true;
                        RepairLeak(hit.collider.gameObject);
                    }
                }
            }
        }

        if (repairProgressBar != null)
        {
            if (isRepairing)
            {
                repairProgressBar.gameObject.SetActive(true);
                repairProgressBar.value = currentRepairProgress;
            }
            else
            {
                repairProgressBar.gameObject.SetActive(false);
            }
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
            xRotation = 0;
            drivingYRotation = 0;

            yield return null;
        }

        isDriving = true;
        isTransitioning = false;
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

        if (Physics.Raycast(submarineBody.position, Vector3.down, out hit, 20f, layerMask))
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
            yVelocity = -subDrag * 5f;
            Quaternion flatRotation = Quaternion.Euler(0, submarineBody.eulerAngles.y, 0);
            submarineBody.rotation = Quaternion.Slerp(submarineBody.rotation, flatRotation, Time.deltaTime * 3f);
        }

        Vector3 targetVelocity = moveDirection * (move * subMoveSpeed);
        targetVelocity.y += yVelocity;
        currentSubVelocity = Vector3.Lerp(currentSubVelocity, targetVelocity, subDrag * Time.deltaTime);
        if (subCharacterController != null) subCharacterController.Move(currentSubVelocity * Time.deltaTime);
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
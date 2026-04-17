using System.Collections;
using UnityEngine;

public class MechanicalClaw : MonoBehaviour
{
    [Header("Claw Parts")]
    public Transform clawOrigin;
    public Transform clawModel;
    public LineRenderer armRod;

    [Header("Arm Settings")]
    public float maxReach = 20f;
    public float extendSpeed = 15f;
    public float retractSpeed = 8f;

    // === เปลี่ยนปุ่มกดเป็น Q ตรงนี้ ===
    public KeyCode grabKey = KeyCode.Q;

    private bool isWorking = false;

    void Start()
    {
        if (clawModel != null && clawOrigin != null)
        {
            clawModel.position = clawOrigin.position;
            clawModel.rotation = clawOrigin.rotation;
        }
    }

    void Update()
    {
        if (armRod != null && clawModel != null && clawOrigin != null)
        {
            armRod.SetPosition(0, clawOrigin.position);
            armRod.SetPosition(1, clawModel.position);
        }

        if (Input.GetKeyDown(grabKey) && !isWorking)
        {
            StartCoroutine(OperateClawRoutine());
        }
    }

    IEnumerator OperateClawRoutine()
    {
        isWorking = true;
        RaycastHit hit;
        Transform targetObject = null;

        Vector3 targetPos = clawOrigin.position + clawOrigin.forward * maxReach;

        if (Physics.Raycast(clawOrigin.position, clawOrigin.forward, out hit, maxReach))
        {
            if (hit.collider.CompareTag("Supply"))
            {
                targetPos = hit.point;
                targetObject = hit.transform;
            }
            else
            {
                targetPos = hit.point;
            }
        }

        while (Vector3.Distance(clawModel.position, targetPos) > 0.1f)
        {
            clawModel.position = Vector3.MoveTowards(clawModel.position, targetPos, extendSpeed * Time.deltaTime);
            yield return null;
        }

        if (targetObject != null)
        {
            Debug.Log("Clamped!");
            targetObject.SetParent(clawModel);
            targetObject.localPosition = Vector3.zero;
        }

        yield return new WaitForSeconds(0.5f);

        while (Vector3.Distance(clawModel.position, clawOrigin.position) > 0.1f)
        {
            clawModel.position = Vector3.MoveTowards(clawModel.position, clawOrigin.position, retractSpeed * Time.deltaTime);
            yield return null;
        }

        if (targetObject != null)
        {
            Destroy(targetObject.gameObject);
            Debug.Log("Supply Stored! System Recovered.");
        }

        clawModel.position = clawOrigin.position;
        clawModel.rotation = clawOrigin.rotation;

        isWorking = false;
    }
}
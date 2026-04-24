using UnityEngine;
using System.Collections;

public class SubmarinePhotoSystem : MonoBehaviour
{
    public SubmarineController subController; // ลากตัวเรือมาใส่
    public Camera photoCamera;               // ลาก FixedFrontCamera มาใส่
    public Light photoFlash;                 // (Optional) แสงแฟลชหน้ารถ
    public AudioSource shutterSound;         // เสียง "แชะ!"

    void Update()
    {
        // ถ่ายได้เมื่อกำลังขับรถและมีพลังงานเท่านั้น
        if (subController.isDriving && subController.hasPower)
        {
            if (Input.GetKeyDown(KeyCode.Space)) // กด Space เพื่อถ่าย
            {
                StartCoroutine(CaptureRoutine());
            }
        }
    }

    IEnumerator CaptureRoutine()
    {
        if (shutterSound) shutterSound.Play();
        if (photoFlash) photoFlash.enabled = true;

        // สั่งให้กล้องทำงานแค่เฟรมเดียวเพื่อประหยัดสเปค
        photoCamera.enabled = true;
        photoCamera.Render();

        yield return new WaitForSeconds(0.1f); // แฟลชสว่างแวบเดียว

        if (photoFlash) photoFlash.enabled = false;
        photoCamera.enabled = false;
    }
}
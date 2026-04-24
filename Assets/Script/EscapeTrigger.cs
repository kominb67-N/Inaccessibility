using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class EscapeTrigger : MonoBehaviour
{
    public GameObject blackScreen; // ลากจอดำมาใส่

    private bool hasEscaped = false;

    void OnTriggerEnter(Collider other)
    {
        // เช็คว่าเรือขับมาชนกล่องนี้
        if (!hasEscaped && other.GetComponentInParent<SubmarineController>() != null)
        {
            hasEscaped = true;
            StartCoroutine(WinSequence());
        }
    }

    IEnumerator WinSequence()
    {
        Debug.Log("🎉 หนีรอดแล้ว!");

        // ตัดเข้าจอดำ
        if (blackScreen != null)
            blackScreen.SetActive(true);

        // รอ 3 วินาทีให้หายใจโล่งอก
        yield return new WaitForSeconds(3f);

        // ปลดล็อคเมาส์
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // กลับไปหน้า Main Menu (แก้ชื่อในวงเล็บให้ตรงกับชื่อฉาก Menu คุณด้วยนะครับ)
        SceneManager.LoadScene("MainMenu");
    }
}
using UnityEngine;
using UnityEngine.UI; // 🟢 เพิ่มการเรียกใช้ UI
using System.Collections;
using TMPro;
public class EscapeTrigger : MonoBehaviour
{
    public GameObject blackScreen;
    public TMP_Text endingText;

    private bool hasEscaped = false;

    void OnTriggerEnter(Collider other)
    {
        if (!hasEscaped && other.GetComponentInParent<SubmarineController>() != null)
        {
            hasEscaped = true;
            StartCoroutine(WinSequence());
        }
    }

    IEnumerator WinSequence()
    {
        Debug.Log("🎉 หนีรอดแล้ว!");

        // 🟢 เปิดจอดำ และโชว์ข้อความ Escape Ending
        if (blackScreen != null) blackScreen.SetActive(true);
        if (endingText != null)
        {
            endingText.gameObject.SetActive(true);
            endingText.text = "Scene 2/4: Escape ending";
            endingText.color = Color.white;
        }

        yield return new WaitForSeconds(4f); // รอ 4 วินาทีให้คนเล่นโล่งใจ

        // 🟢 ออกจากเกม
        QuitGame();
    }

    void QuitGame()
    {
        Debug.Log("ออกจากเกม!");
        Application.Quit(); // คำสั่งปิดเกม .exe

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // ปิดโหมด Play ใน Editor
#endif
    }
}
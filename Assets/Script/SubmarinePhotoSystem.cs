using UnityEngine;
using TMPro;
using UnityEngine.Video;
using System.Collections.Generic;
using System.Collections;
using UnityEngine.UI;

public class SubmarinePhotoSystem : MonoBehaviour
{
    [Header("System")]
    public SubmarineController subController;
    public Camera photoCamera;
    public Light photoFlash;
    public AudioSource shutterSound;

    // 🟢 อ้างอิงถึงสคริปต์ผี เพื่อสั่งให้มันหยุด!
    [Header("Ghost Reference")]
    public GhostChaser ghostScript;

    [Header("Ending 3 (ชาววิลทรัม)")]
    public string viltrumiteTag = "Viltrumite";
    public int requiredPhotos = 5;
    public float scanDistance = 100f;
    private int currentPhotoCount = 0;
    public VideoPlayer secretVideoPlayer;

    [Header("Ending 4: True Ending (Waifu Route)")]
    public string angelTag = "AngelStatue";
    public int requiredAngelPhotos = 3;
    public AudioSource angelScreamSound;
    public VideoPlayer waifuVideoPlayer;

    [Header("Hallucination System (Trench Style)")]
    public Camera cutsceneCamera;
    public Transform[] cutscenePoints;
    public GameObject glitchOverlay;

    private List<GameObject> photographedAngels = new List<GameObject>();

    [Header("UI Scene")]
    public GameObject blackScreen;
    public TMP_Text endingText;

    private bool isEndingTriggered = false;

    void Update()
    {
        if (isEndingTriggered) return;

        if (subController.isDriving && subController.hasPower)
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                StartCoroutine(CaptureRoutine());
            }
        }
    }

    IEnumerator CaptureRoutine()
    {
        if (shutterSound) shutterSound.Play();
        if (photoFlash) photoFlash.enabled = true;

        photoCamera.enabled = true;
        photoCamera.Render();

        RaycastHit hit;
        if (Physics.Raycast(photoCamera.transform.position, photoCamera.transform.forward, out hit, scanDistance))
        {
            if (hit.collider.CompareTag(viltrumiteTag))
            {
                currentPhotoCount++;
                if (currentPhotoCount >= requiredPhotos) StartCoroutine(TriggerViltrumiteEnding());
            }
            else if (hit.collider.CompareTag(angelTag))
            {
                GameObject angel = hit.collider.gameObject;

                if (!photographedAngels.Contains(angel))
                {
                    photographedAngels.Add(angel);
                    angel.SetActive(false);

                    StartCoroutine(FlashHallucination());

                    if (photographedAngels.Count >= requiredAngelPhotos)
                    {
                        StartCoroutine(TriggerTrueEnding());
                    }
                }
            }
        }

        yield return new WaitForSeconds(0.1f);

        if (photoFlash) photoFlash.enabled = false;
        photoCamera.enabled = false;
    }

    IEnumerator FlashHallucination()
    {
        if (angelScreamSound) angelScreamSound.Play();

        bool hasCutsceneCam = (cutsceneCamera != null);

        if (hasCutsceneCam && subController.playerCamera != null)
        {
            subController.playerCamera.enabled = false;
            cutsceneCamera.enabled = true;
        }

        for (int i = 0; i < 2; i++)
        {
            if (hasCutsceneCam && cutscenePoints.Length > 0)
            {
                Transform pt = cutscenePoints[Random.Range(0, cutscenePoints.Length)];
                cutsceneCamera.transform.position = pt.position;
                cutsceneCamera.transform.rotation = pt.rotation;
            }

            if (glitchOverlay != null) glitchOverlay.SetActive(true);
            yield return new WaitForSeconds(0.1f);

            if (glitchOverlay != null) glitchOverlay.SetActive(false);
            yield return new WaitForSeconds(0.1f);
        }

        if (hasCutsceneCam) cutsceneCamera.enabled = false;
        if (subController.playerCamera != null) subController.playerCamera.enabled = true;
    }

    IEnumerator TriggerViltrumiteEnding()
    {
        isEndingTriggered = true;
        if (subController != null) subController.isDriving = false;

        if (secretVideoPlayer != null)
        {
            secretVideoPlayer.Play();
            yield return new WaitForSeconds((float)secretVideoPlayer.clip.length);
            secretVideoPlayer.gameObject.SetActive(false);
        }

        ShowBlackScreen("Scene 3/4: Think, Mark! Think!", Color.yellow);
        yield return new WaitForSeconds(4f);
        QuitGame();
    }

    IEnumerator TriggerTrueEnding()
    {
        isEndingTriggered = true;
        if (subController != null) subController.isDriving = false;

        // 🟢 สั่งปิดผีทันที! จะได้ไม่มีเสียงคลานกวนใจตอนดู Waifu!
        if (ghostScript != null)
        {
            ghostScript.ForceStopGhost();
        }

        yield return new WaitForSeconds(0.5f);

        if (waifuVideoPlayer != null)
        {
            waifuVideoPlayer.Play();
            yield return new WaitForSeconds((float)waifuVideoPlayer.clip.length);
            waifuVideoPlayer.gameObject.SetActive(false);
        }

        ShowBlackScreen("Scene 4/4: True Ending (Waifu Route)", Color.magenta);
        yield return new WaitForSeconds(4f);
        QuitGame();
    }

    void ShowBlackScreen(string text, Color color)
    {
        if (blackScreen != null) blackScreen.SetActive(true);
        if (endingText != null)
        {
            endingText.gameObject.SetActive(true);
            endingText.text = text;
            endingText.color = color;
        }
    }

    void QuitGame()
    {
        Debug.Log("ออกจากเกม!");
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }
}
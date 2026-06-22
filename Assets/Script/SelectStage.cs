using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

public class SelectStage : MonoBehaviour
{
    [System.Serializable]
    public class StageData
    {
        [Tooltip("Nama Stage yang juga digunakan sebagai nama Scene yang akan dimuat.")]
        public string stageSceneName;
        
        [Tooltip("Gambar Splash Art untuk stage ini.")]
        public Sprite splashArt;
        
        [Tooltip("Gambar Font/Logo Judul untuk stage ini.")]
        public Sprite fontArt;
        
        [Tooltip("GameObject Minimap milik stage ini (bagian dari MinimapZoom).")]
        public GameObject minimap;
    }

    [Header("UI References")]
    [Tooltip("Komponen Image UI untuk menampilkan Splash Art.")]
    public Image splashImage;
    
    [Tooltip("Komponen Image UI untuk menampilkan Font/Logo Judul.")]
    public Image fontImage;
    
    [Tooltip("GameObject utama penampung kumpulan minimap (MinimapZoom).")]
    public GameObject minimapZoom;

    [Header("Minimap Zoom Settings")]
    [Tooltip("Faktor perbesaran skala untuk GameObject Minimap yang sedang aktif (dipilih).")]
    public float minimapZoomMultiplier = 1.3f;

    [Header("Navigation Buttons")]
    [Tooltip("Tombol untuk geser ke stage sebelumnya (kiri).")]
    public Button buttonLeft;
    
    [Tooltip("Tombol untuk geser ke stage berikutnya (kanan).")]
    public Button buttonRight;

    [Header("Animation & Scene Transition")]
    [Tooltip("Animator untuk memainkan transisi pembukaan stage.")]
    public Animator animator;
    
    [Tooltip("Nama state animasi transisi yang akan dimainkan.")]
    public string openAnimationName = "StageOpen";
    
    [Tooltip("Delay waktu tunggu (dalam detik) sebelum scene baru dimuat (untuk memberi waktu animasi selesai).")]
    public float loadSceneDelay = 1.0f;

    [Header("Stage List")]
    [Tooltip("Daftar stage yang bisa dipilih. Tambahkan elemen di sini pada Inspector.")]
    public List<StageData> stages = new List<StageData>();

    private int currentStageIndex = 0;
    private bool isTransitioning = false;
    private Dictionary<GameObject, Vector3> originalMinimapScales = new Dictionary<GameObject, Vector3>();

    void Start()
    {
        // Hubungkan fungsi tombol navigasi secara otomatis jika diisi di Inspector
        if (buttonLeft != null)
            buttonLeft.onClick.AddListener(PreviousStage);

        if (buttonRight != null)
            buttonRight.onClick.AddListener(NextStage);

        // Tampilkan data stage pertama kali
        UpdateStageUI();
    }

    void Update()
    {
        if (isTransitioning || stages.Count == 0) return;

        // Mendeteksi ketika menekan tombol "Z"
        if (Input.GetKeyDown(KeyCode.Z))
        {
            StartTransition();
        }
    }

    public void NextStage()
    {
        if (isTransitioning || stages.Count == 0) return;

        currentStageIndex = (currentStageIndex + 1) % stages.Count;
        UpdateStageUI();
    }

    public void PreviousStage()
    {
        if (isTransitioning || stages.Count == 0) return;

        currentStageIndex = (currentStageIndex - 1 + stages.Count) % stages.Count;
        UpdateStageUI();
    }

    void UpdateStageUI()
    {
        if (stages.Count == 0) return;

        StageData currentStage = stages[currentStageIndex];

        if (splashImage != null)
            splashImage.sprite = currentStage.splashArt;

        if (fontImage != null)
            fontImage.sprite = currentStage.fontArt;

        // Perbarui skala semua objek minimap di list
        for (int i = 0; i < stages.Count; i++)
        {
            GameObject mm = stages[i].minimap;
            if (mm != null)
            {
                // Rekam skala asli saat pertama kali diakses
                if (!originalMinimapScales.ContainsKey(mm))
                {
                    originalMinimapScales[mm] = mm.transform.localScale;
                }

                // Jika terpilih, perbesar skala sedikit
                if (i == currentStageIndex)
                {
                    mm.transform.localScale = originalMinimapScales[mm] * minimapZoomMultiplier;
                }
                else
                {
                    mm.transform.localScale = originalMinimapScales[mm];
                }
            }
        }
    }

    public void StartTransition()
    {
        if (isTransitioning || stages.Count == 0) return;

        StartCoroutine(TransitionCoroutine());
    }

    private IEnumerator TransitionCoroutine()
    {
        isTransitioning = true;

        if (animator != null)
        {
            animator.Play(openAnimationName);
        }

        Debug.Log("Memulai transisi: Memainkan animasi '" + openAnimationName + "'...");

        // Tunggu durasi animasi sebelum berpindah scene
        yield return new WaitForSeconds(loadSceneDelay);

        string sceneToLoad = stages[currentStageIndex].stageSceneName;
        if (!string.IsNullOrEmpty(sceneToLoad))
        {
            Debug.Log("Pindah ke scene: " + sceneToLoad);
            SceneManager.LoadScene(sceneToLoad);
        }
        else
        {
            Debug.LogError("Gagal memuat scene: Nama scene kosong pada list stage index ke-" + currentStageIndex);
            isTransitioning = false;
        }
    }
}

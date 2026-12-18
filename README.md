# Tilika — Aplikasi Android AR Pengenalan Komponen Laptop

Proyek Tugas Akhir **"Pemanfaatan Augmented Reality untuk Pengenalan Komponen Laptop Berbasis Android Menggunakan Metode MDLC"**  
Peneliti: **Sajudin Ma'ruf** (NPM: `2314372028`)  
Mitra Penelitian: **PT Arah Baru Selayar**

---

## Ringkasan
**Tilika** adalah aplikasi edukasi Android luring (*100% offline*) berbasis **Augmented Reality (AR) markerless** yang memungkinkan pengguna memvisualisasikan **8 model laptop 3D** beserta **8 komponen internal standarnya** secara interaktif (rotasi 360°, *pinch-to-zoom*, *Exploded View*, *tap highlight*, tema terang/gelap, serta modal informasi edukatif lengkap dengan tab Fungsi, Rawat, Gejala, dan Rujukan daring). Aplikasi juga menyediakan mode **Scan Unit Mitra** (*AR Tracked Image*) khusus untuk unit studi terdaftar dari PT Arah Baru Selayar.

> **Ruang Lingkup:** Aplikasi ini bersifat murni edukatif & deskriptif (tanpa backend server, tanpa SDK AR berbayar, tanpa target iOS, dan tanpa sistem pakar diagnosis otomatis).

---

## Stack Teknologi
- **Game Engine:** Unity 6 (`6000.6.9f1`) + Universal Render Pipeline (URP)
- **AR Framework:** Unity AR Foundation + Google ARCore XR Plugin (Android API 26+, ARM64, IL2CPP)
- **Input:** Unity New Input System (`EnhancedTouch`)
- **3D Modeling:** Blender `5.3.0` (ekspor `.fbx` skala `1:1` meter)
- **Branding:** Master vektor SVG (`Assets_Raw/Branding/`) dengan Android Adaptive Icon & Splash Screen

---

## Struktur Repositori
```text
Tilika/
├── AGENTS.md                        # Aturan pengembangan, standar kode, & kontrak aset 3D
├── README.md                        # Panduan ringkas repositori ini
├── Assets_Raw/                      # File sumber 3D Blender (.blend) & master vektor Branding (.svg)
├── Referensi/                       # Kumpulan jurnal & literatur referensi (PDF)
├── docs/
│   ├── PRD.md                       # Product Requirements Document (FR-01 s.d. FR-08)
│   ├── ARCHITECTURE.md              # Spesifikasi arsitektur teknis Unity
│   ├── COMPONENT_DATA_SPEC.md       # Skema JSON & daftar 8 komponen standar
│   ├── LAPTOP_CATALOG_ROADMAP.md    # Daftar & status 8 model laptop katalog
│   ├── images/                      # Diagram MDLC, screenshot Blender, & hasil Black-Box Testing
│   └── proposal/                    # Proposal TA (.pdf), Presentasi Sempro (.pptx), & Jurnal JNASTEK (.docx)
└── unity/                           # Proyek Unity 6 utama
    └── Assets/_Project/
        ├── Fonts/                   # Aset font TMP (Radio Canada Big, Red Hat Text, Source Code Pro)
        ├── Materials/               # Material URP/Lit & highlight komponen
        ├── Models/                  # 8 aset 3D laptop final (.fbx)
        ├── Prefabs/                 # Prefab laptop & visualizer AR Plane
        ├── Resources/Data/          # Data JSON lokal (fallback & per-model di Models/)
        ├── Scenes/                  # 01_MainMenu, 02_AR_Markerless, 03_AR_ScanMitra
        ├── ScriptableObjects/       # LaptopCatalogSO & MitraReferenceLibrary
        ├── Scripts/                 # Core/, Data/, AR/, Interaction/, UI/, Editor/
        └── Sprites/                 # Aset UI 9-slice, ikon, maskot, & Branding/
```

---

## Cara Menjalankan & Build
1. Buka folder **`unity/`** menggunakan **Unity Hub** dengan **Unity `6000.6.9f1`** (Android Build Support + IL2CPP terpasang).
2. Untuk uji cepat di Editor (XR Simulation): buka `unity/Assets/_Project/Scenes/01_MainMenu.unity` lalu tekan **Play**.
3. Untuk membangun ulang prefab, katalog, ikon, dan seluruh scene secara otomatis: klik menu **`Tilika > Build All Assets & Scenes`**.
4. Untuk build Android `.apk`: klik menu **`Tilika > Build Android APK`** (atau `File > Build Profiles > Android > Build`). Output tersimpan di `unity/Builds/Tilika_AR_Test.apk` (otomatis diabaikan oleh `.gitignore`).
5. Untuk memasang APK ke perangkat Android nyata via `adb`:
   ```bash
   adb install -r unity/Builds/Tilika_AR_Test.apk
   ```

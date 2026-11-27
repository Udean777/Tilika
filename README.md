# Tilika — Aplikasi Android AR Pengenalan Komponen Laptop

Proyek Tugas Akhir **"Pengembangan Aplikasi Android berbasis Augmented Reality untuk Pengenalan Komponen Laptop Menggunakan Metode MDLC"**  
Peneliti: **Sajudin Ma'ruf** (NPM: `2314372028`)

---

## Ringkasan
**Tilika** adalah aplikasi edukasi Android berbasis **Augmented Reality (AR) markerless** yang memungkinkan pengguna memvisualisasikan model 3D laptop beserta 8 komponen internalnya secara interaktif (rotasi 360°, *pinch-to-zoom*, *Exploded View*, *tap highlight*, serta modal informasi edukatif lengkap dengan tautan rujukan daring) dan mendukung mode **Scan Unit Mitra** (*AR Tracked Image*).

> **Ruang Lingkup:** Aplikasi ini bersifat murni edukatif & deskriptif (tanpa backend server, tanpa SDK AR berbayar, dan tanpa sistem pakar diagnosis otomatis).

---

## Stack Teknologi
- **Game Engine:** Unity 6 (`6000.6.9f1`) + Universal Render Pipeline (URP)
- **AR Framework:** Unity AR Foundation `6.6.2` + Google ARCore XR Plugin `6.6.2` (Android API 24+, ARM64, IL2CPP)
- **Input:** Unity New Input System (`EnhancedTouch`)
- **3D Modeling:** Blender `5.3.0` (ekspor `.fbx` skala `1:1` meter)

---

## Struktur Repositori
```text
Tilika/
├── AGENTS.md                   # Aturan pengembangan, standar kode, & kontrak aset 3D
├── README.md                   # Panduan ringkas repositori ini
├── Assets_Raw/                 # File sumber 3D Blender (.blend)
├── Referensi/                  # Kumpulan jurnal & literatur referensi (PDF)
├── docs/
│   ├── PRD.md                  # Product Requirements Document (FR-01 s.d. FR-08)
│   ├── ARCHITECTURE.md         # Spesifikasi arsitektur teknis Unity
│   ├── COMPONENT_DATA_SPEC.md  # Skema JSON & daftar 8 komponen standar
│   └── proposal/               # Dokumen Proposal TA (.docx, .pdf) & Presentasi Sempro (.pptx)
└── Tilika/                     # Proyek Unity 6 utama
    └── Assets/_Project/
        ├── Materials/          # Material URP/Lit & highlight komponen
        ├── Models/             # Aset 3D final (.fbx)
        ├── Prefabs/            # Prefab laptop & visualizer AR Plane
        ├── Resources/Data/     # laptop_components.json (data edukatif lokal)
        ├── Scenes/             # 01_MainMenu, 02_AR_Markerless, 03_AR_ScanMitra
        ├── ScriptableObjects/  # LaptopCatalogSO & MitraReferenceLibrary
        └── Scripts/            # Core/, Data/, AR/, Interaction/, UI/, Editor/
```

---

## Cara Menjalankan & Build
1. Buka folder `Tilika/` menggunakan **Unity Hub** dengan **Unity `6000.6.9f1`** (Android Build Support + IL2CPP terpasang).
2. Untuk uji cepat di Editor (XR Simulation): buka `Assets/_Project/Scenes/01_MainMenu.unity` lalu tekan **Play**.
3. Untuk membangun ulang prefab, katalog, dan seluruh scene secara otomatis: klik menu **`Tilika > Build All Assets & Scenes`**.
4. Untuk build Android `.apk`: `File > Build Profiles > Android > Build` (output default diarahkan ke `Tilika/Builds/`, yang otomatis diabaikan oleh `.gitignore`).

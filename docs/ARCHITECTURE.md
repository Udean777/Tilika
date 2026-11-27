# Technical Architecture Specification

Dokumen ini menjelaskan arsitektur teknis aplikasi Unity AR Foundation agar pengembangan tetap modular, rapi, dan mudah di-maintain.

---

## 1. Struktur Folder Proyek Unity (`Tilika/`)
```text
Tilika/
├── Assets/
│   ├── _Project/
│   │   ├── Materials/          # Material standar & material highlight komponen
│   │   ├── Models/             # File .fbx hasil olahan Blender
│   │   ├── Prefabs/
│   │   │   ├── Laptops/        # Prefab model laptop siap pakai (berisi collider & offset explode)
│   │   │   └── UI/             # Prefab card katalog, tombol rujukan, indikator plane
│   │   ├── Resources/
│   │   │   └── Data/
│   │   │       └── laptop_components.json
│   │   ├── Scenes/
│   │   │   ├── 01_MainMenu.unity
│   │   │   ├── 02_AR_Markerless.unity
│   │   │   └── 03_AR_ScanMitra.unity
│   │   ├── ScriptableObjects/
│   │   │   ├── LaptopCatalogSO.asset
│   │   │   └── MitraReferenceLibrary.asset  # XRReferenceImageLibrary
│   │   └── Scripts/
│   │       ├── Core/
│   │       │   ├── AppSceneManager.cs       # Transisi antar scene & exit app
│   │       │   └── SelectedLaptopContext.cs # Menyimpan model laptop yang dipilih user
│   │       ├── Data/
│   │       │   ├── ComponentModels.cs       # DTO: LaptopData, ComponentInfo, ReferenceLink
│   │       │   ├── ComponentRepository.cs   # Load & query JSON secara efisien (cached)
│   │       │   └── LaptopCatalogSO.cs       # Daftar model laptop (id, nama, thumbnail, prefab)
│   │       ├── AR/
│   │       │   ├── PlanePlacementController.cs  # ARRaycastManager + ARPlaneManager + fallback placement
│   │       │   ├── MitraScanController.cs       # ARTrackedImageManager untuk unit mitra
│   │       │   └── ObjectTransformGesture.cs    # Rotasi 360° (yaw+pitch) 1 jari & pinch-to-zoom 2 jari
│   │       ├── Interaction/
│   │       │   ├── InteractableComponent.cs     # Dipasang pada tiap Part_* + highlight visual
│   │       │   ├── ComponentRaycaster.cs        # Tap detection (New Input System + Physics.Raycast)
│   │       │   └── ExplodedViewController.cs    # Animasi halus buka/tutup komponen laptop
│   │       ├── UI/
│   │       │   ├── MainMenuController.cs
│   │       │   ├── LaptopCatalogUI.cs
│   │       │   ├── ARHudController.cs
│   │       │   └── ComponentInfoModal.cs        # Modal nama, fungsi, perawatan, kerusakan, rujukan
│   │       └── Editor/
│   │           └── TilikaProjectBuilder.cs      # Automasi setup prefab, katalog, & 3 scene utama
│   └── XR/                     # Konfigurasi XR Plug-in Management (ARCore)
└── Packages/
    └── manifest.json
```

---

## 2. Alur Komunikasi Antar Modul
```mermaid
flowchart LR
    Menu["MainMenu / CatalogUI"] -->|Set Model| Context["SelectedLaptopContext"]
    Context -->|Load Prefab| Place["PlanePlacementController"]
    Mitra["MitraScanController"] -->|Spawn Overlay| Laptop["Laptop 3D Prefab"]
    Place -->|Spawn Instance| Laptop
    Laptop -->|Tap Part_*| Ray["ComponentRaycaster"]
    Ray -->|Event OnComponentSelected| HUD["ARHudController"]
    HUD -->|Query ID| Repo["ComponentRepository (JSON)"]
    Repo -->|ComponentInfo| Modal["ComponentInfoModal"]
    Modal -->|OpenURL| Browser["Android Browser / YouTube"]
```

---

## 3. Desain Mekanisme Inti
### A. Exploded View Otomatis (`ExplodedViewController`)
- Setiap objek `Part_*` (dan `Case_Top`) di dalam Prefab laptop memiliki komponen kecil berisi `Vector3 explodedOffset` (misal naik `+0.08m` pada sumbu Y).
- Saat tombol **"Buka Komponen"** ditekan, skrip menginterpolasi (`Vector3.Lerp` / coroutine) posisi lokal tiap bagian dari `originalLocalPos` ke `originalLocalPos + explodedOffset`.
- Keuntungan: Tidak perlu membuat animasi keyframe manual untuk setiap model laptop baru — cukup pasang skrip dan atur arah geser komponennya.

### B. Seleksi & Highlight Komponen (`ComponentRaycaster` + `InteractableComponent`)
- Setiap `Part_*` memiliki `MeshCollider` atau `BoxCollider`.
- Saat user melakukan *single tap* (bukan drag/pinch), `ComponentRaycaster` menembakkan `Physics.Raycast` dari kamera AR.
- Jika mengenai `InteractableComponent`:
  1. Komponen sebelumnya dikembalikan ke material asli.
  2. Komponen terpilih diganti materialnya ke material *highlight* (atau *emission* lembut).
  3. Event `OnComponentSelected(string componentId)` dipanggil → `ComponentInfoModal` mengambil data dari `ComponentRepository` dan menampilkannya.

### C. Mode Scan Objek Terdaftar Mitra (`MitraScanController`)
- Menggunakan `ARTrackedImageManager` bawaan AR Foundation.
- Target gambar di `XRReferenceImageLibrary` adalah foto area khas laptop mitra (misalnya area *palmrest/keyboard* dengan stiker seri atau label aset mitra) lengkap dengan dimensi fisik dalam meter.
- Saat `trackedImagesChanged` mendeteksi status `TrackingState.Tracking`, prefab komponen internal laptop mitra di-instantiate sebagai child dari `ARTrackedImage.transform` sehingga posisinya terkunci presisi di atas unit laptop fisik.

---

## 4. Penanganan Edge Case di Android
- **Tap vs Gesture Konflik:** `ComponentRaycaster` mengabaikan sentuhan jika pointer berada di atas elemen UI (`EventSystem.current.IsPointerOverGameObject(fingerId)`) atau jika jari bergerak melebihi threshold (dianggap drag rotasi, bukan tap).
- **Izin Kamera:** AR Foundation meminta izin kamera otomatis, namun HUD tetap menampilkan pesan ramah jika izin ditolak atau perangkat tidak mendukung ARCore.
- **Keterbatasan Cahaya / Permukaan Polos:** Tampilkan petunjuk singkat di HUD (*"Arahkan kamera ke permukaan datar dengan pencahayaan cukup"*) sampai plane pertama terdeteksi.

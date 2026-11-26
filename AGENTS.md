# AGENTS.md — Panduan Pengembangan Proyek AR Komponen Laptop

Dokumen ini menjadi aturan kerja wajib bagi AI coding agent maupun developer manusia yang mengerjakan proyek Tugas Akhir **"Pengembangan Aplikasi Android berbasis Augmented Reality untuk Pengenalan Komponen Laptop Menggunakan Metode MDLC"**.

---

## 1. Stack & Batasan Teknis
- **Game Engine:** Unity 6 (`6000.6.9f1`)
- **AR Framework:** Unity **AR Foundation** + **Google ARCore XR Plugin** (Android only)
- **3D Tool:** **Blender 5.3.0** (output `.fbx` ke Unity)
- **Bahasa Pemrograman:** C# (Unity), Python (`bpy` untuk automasi Blender CLI)
- **Larangan Keras (Sesuai Batasan Proposal):**
  - JANGAN menambahkan Vuforia, Wikitude, atau SDK AR berbayar/pihak ketiga di luar AR Foundation + ARCore.
  - JANGAN menambahkan mesin diagnosis otomatis / sistem pakar / inferensi *forward chaining*. Informasi kerusakan hanya bersifat edukatif & deskriptif.
  - JANGAN menambahkan backend server/API eksternal. Semua data komponen bersifat lokal (JSON / ScriptableObject).
  - JANGAN membuat target build iOS.

---

## 2. Prinsip Code Best Practices (Anti-Spaghetti & Modular)
Kode harus bersih, ringkas, mudah dibaca oleh penguji/reviewer, dan **tidak menumpuk dalam satu file (*God Class*)**:

1. **Single Responsibility Principle (SRP):**
   - Setiap skrip C# hanya memiliki satu tanggung jawab jelas (maksimal ideal ~100–200 baris).
   - Pisahkan skrip berdasarkan domain folder:
     - `Core/` (manajemen state aplikasi, scene navigation, service locator/event bus ringan)
     - `Data/` (model data C# `[Serializable]`, loader JSON, `ScriptableObject` katalog laptop)
     - `AR/` (plane placement, tracked image mitra, kontrol rotasi/zoom)
     - `Interaction/` (raycast tap komponen, highlight material, animasi *exploded view*)
     - `UI/` (controller layar menu, katalog, HUD AR, modal info komponen)
2. **Data-Driven, Tanpa Hardcode Konten:**
   - Teks nama komponen, fungsi, cara perawatan, ciri kerusakan, dan link rujukan **TIDAK BOLEH** di-hardcode di dalam script UI atau script komponen.
   - Semua konten disimpan terstruktur di `Resources/Data/laptop_components.json` dan dimuat oleh `ComponentRepository`.
3. **Komunikasi Antar Komponen via Event (Decoupling):**
   - Gunakan `System.Action` / C# events atau `UnityEvent` agar `ComponentSelector` (raycast) tidak bergantung langsung pada implementasi `ComponentInfoModal` (UI).
4. **Konvensi Penamaan C#:**
   - Class, Method, Property, Event: `PascalCase` (contoh: `LaptopPlacementController`, `OnComponentSelected`).
   - Private/Serialized field: `_camelCase` dengan `[SerializeField] private` (hindari `public` field langsung untuk enkapsulasi).
   - Parameter & variabel lokal: `camelCase`.
   - Beri XML summary comment (`/// <summary>`) singkat pada class dan public method.
5. **Hindari Duplikasi & Alokasi di `Update()`:**
   - Cache referensi komponen di `Awake()`/`Start()`.
   - Jangan melakukan `GetComponent`, `FindObjectOfType`, atau parsing JSON di dalam `Update()`.

---

## 3. Kontrak Aset 3D (Blender → Unity)
Agar skrip interaksi di Unity bekerja otomatis pada model laptop apa pun:
- **Skala & Satuan:** 1 unit Blender = 1 meter di Unity (ukuran laptop realistis lebar ~0.32–0.36 m).
- **Orientasi:** Depan laptop menghadap sumbu `-Y` di Blender / `+Z` di Unity, sisi atas menghadap `+Z` di Blender / `+Y` di Unity. Apply Transform (`Ctrl+A` → Scale & Rotation) sebelum ekspor `.fbx`.
- **Konvensi Penamaan Mesh/Object Komponen:**
  Setiap komponen yang bisa di-tap wajib diberi nama berawalan `Part_` sesuai ID di JSON:
  - `Part_Processor`
  - `Part_RAM`
  - `Part_Storage`
  - `Part_Battery`
  - `Part_Mainboard`
  - `Part_Cooling`
  - `Part_LCD`
  - `Part_KeyboardIO`
- **Casing / Bagian Non-Interaktif:** Boleh diberi nama `Case_Top`, `Case_Bottom`, dll. (tidak perlu komponen `InteractablePart` kecuali ingin dianimasikan terbuka saat *exploded view*).
- **Optimasi:** Gunakan material sederhana (URP/Lit), hapus kamera & lampu bawaan Blender saat ekspor `.fbx`.

---

## 4. Alur Kerja MDLC di Repository Ini
1. **Concept & Design:** Terdokumentasi di `docs/PRD.md` dan `docs/ARCHITECTURE.md`.
2. **Material Collecting:** Aset 3D mentah di `Assets_Raw/` (jika ada), aset final `.fbx` di Unity `Assets/_Project/Models/`, data teks di `laptop_components.json`.
3. **Assembly:** Implementasi skrip modular C#, Prefab, dan Scene di Unity.
4. **Testing:** Verifikasi unit/edit-mode jika ada + Black Box Testing di perangkat Android nyata via `adb`.
5. **Distribution:** Build `.apk` release/testing dan dokumentasi instalasi.

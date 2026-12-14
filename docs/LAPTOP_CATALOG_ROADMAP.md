# Tilika — Roadmap Katalog 8 Laptop (4 Merek × 2 Model)

Dokumen ini menjadi daftar acuan resmi **8 model laptop** yang akan tersedia di aplikasi **Tilika**. Daftar ini dipilih berdasarkan riset pasar laptop paling banyak digunakan di Indonesia (IDC, Top Brand Index, Katadata KIC, dan tren e-commerce) dengan pembagian **4 merek utama × 2 seri per merek** (1 seri *mainstream/ultrabook* + 1 seri *pro/gaming/workstation*).

Saat ingin membuat atau memperbarui model tertentu, cukup sebutkan **nomor urut** (contoh: *"Buatkan laptop nomor #3"*), lalu ikuti workflow pada `.agents/skills/tilika-app-workflow/SKILL.md`.

---

## Ringkasan Daftar 8 Laptop

| No | Merek | Model Laptop | ID / Nama File Asset (`Assets_Raw/*.blend` & `Models/*.fbx`) | Kategori / Segmen | Status |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **#1** | **Apple** | MacBook Air M4 13" | `MacBookAir_M4_13` | Ultrabook Tipis (*Fanless*) | **Sudah Ada** |
| **#2** | **Apple** | MacBook Pro M4 14" | `MacBookPro_M4_14` | Pro / Kreator (*Active Dual/Single Fan*) | **Sudah Ada** |
| **#3** | **ASUS** | ASUS Vivobook 14 | `AsusVivobook_14` | Mainstream Harian / Mahasiswa | **Sudah Ada** |
| **#4** | **ASUS** | ASUS TUF Gaming A15 | `AsusTUF_A15` | Gaming / Performa Tinggi | **Sudah Ada** |
| **#5** | **Lenovo** | Lenovo IdeaPad Slim 3 14" | `LenovoIdeaPad_Slim3` | Mainstream / Produktivitas | **Sudah Ada** |
| **#6** | **Lenovo** | Lenovo ThinkPad T14 | `LenovoThinkPad_T14` | Bisnis / Korporasi / IT | **Sudah Ada** |
| **#7** | **Acer** | Acer Aspire Lite 14 | `AcerAspire_Lite14` | Entry-Level / Pendidikan | **Sudah Ada** |
| **#8** | **Acer** | Acer Nitro V15 | `AcerNitro_V15` | Gaming / Kreator Entry-Mid | **Sudah Ada** |

---

## Spesifikasi Teknis & Karakteristik 3D per Nomor

Semua model 3D wajib mengikuti kontrak `AGENTS.md`:
- **Skala:** `1 Blender unit = 1 meter`, Apply Transform (Rotation & Scale).
- **Orientasi:** `-Y` forward (Blender) → `+Z` (Unity), `+Z` up (Blender) → `+Y` (Unity).
- **Hierarki Mesh Wajib (10 bagian):** `Case_Top`, `Case_Bottom`, `Part_Processor`, `Part_RAM`, `Part_Storage`, `Part_Battery`, `Part_Mainboard`, `Part_Cooling`, `Part_LCD`, `Part_KeyboardIO`.

### #1 — Apple MacBook Air M4 13" (`MacBookAir_M4_13`)
- **Status:** Sudah ada (`Assets_Raw/MacBookAir_M4_13.blend`).
- **Dimensi Referensi:** ~`0.304 × 0.215 × 0.0113 m`.
- **Karakteristik Internal:** Desain *fanless* (tanpa kipas, `Part_Cooling` berupa *heat spreader* / pelat grafit), Apple Silicon M4 SoC, Unified Memory tersolder, NAND Flash tersolder, baterai Li-Po multi-sel datar.

### #2 — Apple MacBook Pro M4 14" (`MacBookPro_M4_14`)
- **Status:** Sudah ada (`Assets_Raw/MacBookPro_M4_14.blend` & `Tilika/Assets/_Project/Models/MacBookPro_M4_14.fbx`; terdaftar di `TilikaProjectBuilder.cs`).
- **Dimensi Referensi:** ~`0.3126 × 0.2212 × 0.0155 m` (bodi lebih tebal & tegas dibanding Air).
- **Karakteristik Internal:**
  - `Part_Cooling`: Memiliki sistem pendingin aktif (kipas blower + *heatpipe* & sirip *heatsink* di tepi belakang), berbeda dari Air yang *fanless*.
  - `Part_Processor`: Apple M4 / M4 Pro SoC dengan area *die* lebih besar.
  - `Part_RAM` & `Part_Storage`: Unified Memory & NAND Flash terintegrasi di *logic board* gelap khas Apple.
  - `Part_KeyboardIO`: Keyboard hitam *recessed* + *trackpad* Force Touch besar + port lengkap (MagSafe 3, 3× Thunderbolt, HDMI, SD Card slot).

### #3 — ASUS Vivobook 14 (`AsusVivobook_14`)
- **Status:** Sudah ada (`Assets_Raw/AsusVivobook_14.blend`, `Tilika/Assets/_Project/Models/AsusVivobook_14.fbx`, & `AsusVivobook_14.prefab`).
- **Dimensi Referensi:** ~`0.3249 × 0.2139 × 0.0179 m`.
- **Karakteristik Internal:**
  - `Part_Cooling`: *Single fan* + 1 *heatpipe* tembaga menuju sisi belakang/samping.
  - `Part_RAM`: Kombinasi *onboard* + 1 slot SO-DIMM (*upgradable*).
  - `Part_Storage`: 1× M.2 2280 NVMe SSD.
  - `Part_Battery`: Baterai 3-cell persegi panjang di bagian depan bawah.
  - `Case_Top` / `Case_Bottom`: Aksen desain khas ASUS Vivobook (logo/plakat kecil di tutup belakang, engsel *ErgoLift* / 180°).

### #4 — ASUS TUF Gaming A15 (`AsusTUF_A15`)
- **Status:** Sudah ada (`Assets_Raw/AsusTUF_A15.blend`, `Tilika/Assets/_Project/Models/AsusTUF_A15.fbx`, `AsusTUF_A15.prefab`, & `Resources/Data/Models/asus_tuf_a15.json`).
- **Dimensi Referensi:** ~`0.354 × 0.251 × 0.0224 m` (bodi 15,6" lebih lebar dan tebal).
- **Karakteristik Internal:**
  - `Part_Cooling`: Sistem pendingin masif **dual-fan** + beberapa *heatpipe* tembaga menyilang (CPU + dGPU RTX) + 4 ventilasi pembuangan panas.
  - `Part_Processor`: CPU + chip dGPU diskrit terpisah di `Part_Mainboard`.
  - `Part_RAM`: 2× slot SO-DIMM DDR5.
  - `Part_Storage`: 2× slot M.2 NVMe SSD.
  - `Part_KeyboardIO`: Keyboard *full-size* dengan *Numpad* dan aksen tombol WASD transparan/tegas.

### #5 — Lenovo IdeaPad Slim 3 14" (`LenovoIdeaPad_Slim3`)
- **Status:** Sudah ada (`Assets_Raw/LenovoIdeaPad_Slim3.blend`, `Tilika/Assets/_Project/Models/LenovoIdeaPad_Slim3.fbx`, `LenovoIdeaPad_Slim3.prefab`, & `Resources/Data/Models/lenovo_ideapad_slim3.json`).
- **Dimensi Referensi:** ~`0.3243 × 0.2138 × 0.0179 m`.
- **Karakteristik Internal:**
  - `Part_Cooling`: *Single fan* ringkas + 1 *heatpipe*.
  - `Part_RAM`: Memori LPDDR5 tersolder (atau 1 slot SO-DIMM tergantung varian) di *mainboard* ringkas.
  - `Part_Storage`: 1× M.2 NVMe SSD (2242/2280).
  - `Case_Top`: Ciri khas *camera notch* menonjol tipis di bagian atas bezel layar + desain minimalis abu-abu (*Arctic Grey* / *Abyss Blue*).

### #6 — Lenovo ThinkPad T14 (`LenovoThinkPad_T14`)
- **Status:** Sudah ada (`Assets_Raw/LenovoThinkPad_T14.blend`, `Tilika/Assets/_Project/Models/LenovoThinkPad_T14.fbx`, `LenovoThinkPad_T14.prefab`, & `Resources/Data/Models/lenovo_thinkpad_t14.json`).
- **Dimensi Referensi:** ~`0.3159 × 0.2237 × 0.0177 m`.
- **Karakteristik Internal:**
  - `Case_Top` & `Case_Bottom`: Warna hitam *matte* khas ThinkPad dengan rangka kokoh dan engsel logam ganda.
  - `Part_KeyboardIO`: Ciri khas **TrackPoint merah** di tengah keyboard + 3 tombol klik fisik di atas *touchpad*.
  - `Part_Cooling`: *Single/Dual-pipe fan* di sisi kanan/belakang.
  - `Part_RAM` & `Part_Storage`: Slot SO-DIMM + M.2 2280 SSD yang mudah diakses.

### #7 — Acer Aspire Lite 14 (`AcerAspire_Lite14`)
- **Status:** Sudah ada (`Assets_Raw/AcerAspire_Lite14.blend`, `Tilika/Assets/_Project/Models/AcerAspire_Lite14.fbx`, `AcerAspire_Lite14.prefab`, & `Resources/Data/Models/acer_aspire_lite14.json`).
- **Dimensi Referensi:** ~`0.3133 × 0.218 × 0.0169 m`.
- **Karakteristik Internal:**
  - `Part_Cooling`: Kipas tunggal ringkas + *heatpipe* tipis.
  - `Part_Mainboard`: Layout *mainboard* ekonomis, komponen rapi dengan 1× M.2 NVMe SSD dan slot RAM.
  - `Part_Battery`: Baterai 3-cell tipis di sisi depan.
  - `Case_Top`: Desain silver/abu-abu bersih khas lini *entry-level* Acer modern.

### #8 — Acer Nitro V15 (`AcerNitro_V15`)
- **Status:** Sudah ada (`Assets_Raw/AcerNitro_V15.blend`, `Tilika/Assets/_Project/Models/AcerNitro_V15.fbx`, `AcerNitro_V15.prefab`, & `Resources/Data/Models/acer_nitro_v15.json`).
- **Dimensi Referensi:** ~`0.3623 × 0.2398 × 0.0235 m` (bodi 15,6" gaming *entry-mid*).
- **Karakteristik Internal:**
  - `Part_Cooling`: **Dual-fan** asimetris/simetris dengan *heatpipe* ganda menghubungkan CPU & GPU diskrit ke *heatsink* belakang.
  - `Part_RAM`: 2× slot SO-DIMM.
  - `Part_Storage`: 2× slot M.2 NVMe SSD.
  - `Part_KeyboardIO`: Keyboard 15,6" dengan *Numpad* dan *trackpad* agak bergeser ke kiri.

---

## Cara Penggunaan di Prompt Berikutnya

Cukup berikan instruksi singkat seperti:
- `"Buatkan laptop nomor #2 sesuai docs/LAPTOP_CATALOG_ROADMAP.md"`
- `"Lanjutkan pembuatan model #3 dan daftarkan ke TilikaProjectBuilder"`

Agent akan langsung membaca spesifikasi nomor tersebut, membuat model `.blend` di `Assets_Raw/`, mengekspor `.fbx` ke `Tilika/Assets/_Project/Models/`, mendaftarkannya ke `TilikaProjectBuilder.cs` (`LaptopCatalogSO`), serta memvalidasi scene di Unity.

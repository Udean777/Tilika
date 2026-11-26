# Spesifikasi Data Komponen Laptop

Data komponen disimpan pada `Assets/_Project/Resources/Data/laptop_components.json`.  
Konten fungsi, ciri kerusakan, dan cara perawatan dirangkum dari literatur perangkat keras pada proposal, termasuk rujukan tabel kerusakan & penanganan dari *Dari & Sapriadi (2023)*.

---

## 1. Daftar ID Komponen Standar
ID berikut wajib sama dengan akhiran nama objek 3D di Blender (`Part_<ID>`):

| ID Komponen | Nama Tampilan | Contoh Cakupan Materi |
|---|---|---|
| `Processor` | Prosesor (CPU) | Otak pemrosesan instruksi & komputasi laptop |
| `RAM` | Memori (RAM) | Memori sementara untuk aplikasi yang sedang berjalan |
| `Storage` | Penyimpanan (SSD / HDD) | Penyimpanan data permanen & sistem operasi |
| `Battery` | Baterai Laptop | Penyedia daya portabel |
| `Mainboard` | Mainboard / Motherboard | Papan sirkuit utama penghubung seluruh komponen |
| `Cooling` | Sistem Pendingin (Fan & Heatsink) | Pembuangan panas dari CPU/GPU |
| `LCD` | Layar (LCD / Panel) | Perangkat keluaran visual |
| `KeyboardIO` | Keyboard, Touchpad & Port I/O | Perangkat masukan & konektivitas eksternal |

---

## 2. Skema JSON (`laptop_components.json`)
```json
{
  "components": [
    {
      "id": "Processor",
      "name": "Prosesor (CPU)",
      "category": "Pemrosesan",
      "function": "Pusat pemrosesan data dan eksekusi instruksi sistem operasi maupun aplikasi pada laptop.",
      "maintenance": [
        "Jaga suhu kerja agar tidak overheat dengan membersihkan kipas dan saluran udara secara berkala.",
        "Ganti thermal paste setiap 1–2 tahun sekali atau saat suhu laptop terasa tidak wajar.",
        "Hindari menggunakan laptop di atas permukaan empuk seperti kasur yang menutup ventilasi udara."
      ],
      "damageSymptoms": [
        "Laptop tiba-tiba restart atau mati sendiri saat beban kerja tinggi.",
        "Mesin hidup sebentar lalu langsung mati atau gagal booting.",
        "Laptop mati total meski arus daya terpasang normal."
      ],
      "references": [
        {
          "title": "Mengenal Fungsi Prosesor Laptop dan Cara Merawatnya",
          "type": "Artikel",
          "url": "https://example.com/artikel-prosesor"
        },
        {
          "title": "Cara Kerja & Perawatan Thermal Paste CPU Laptop",
          "type": "Video",
          "url": "https://www.youtube.com/watch?v=example"
        }
      ]
    }
  ]
}
```

---

## 3. Catatan Pengembangan Konten
1. Setiap komponen minimal memiliki **3 poin cara perawatan**, **3 poin ciri kerusakan**, dan **2 tautan rujukan** (artikel/blog dan video YouTube yang aktif dan relevan).
2. Jika ada perbedaan detail antar model laptop (misalnya RAM *on-board* vs *SO-DIMM*, atau HDD 2.5" vs SSD M.2 NVMe), `ComponentRepository` dapat mendukung override per `laptopId` opsional tanpa memecah skema dasar.
3. Seluruh kalimat bersifat **edukatif** (menjelaskan ciri-ciri awal dan perawatan), tidak memberikan klaim diagnosis pasti.

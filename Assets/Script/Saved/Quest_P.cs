using UnityEngine;
using System.Collections.Generic;

public class S_Quest_PayasWasteland : MonoBehaviour {
    [Header("Prefabs untuk Quest_Spawn")]
    public GameObject trainingDummyPrefab;   // Manekin dummy batu & clay (3 unit)
    public GameObject swordInGroundPrefab;   // Pedang tertancap di tanah
    public GameObject caveBoulderPrefab;     // Batu besar penyumbat goa

    private void Start() {
        Quest payasQuest = BuildPayasWastelandQuest();
        Game_Quest.Instance?.StartQuest(payasQuest);
    }

    public Quest BuildPayasWastelandQuest()
    {
        var quest = new Quest()
        {
            ID = "Q_PAYAS_01",
            Title = "Payas Wasteland: Rahasia Goa Vulkanik",
            Stages = new List<Quest_Stage>()
        };

        // STAGE 1: Pengawasan di Goa Vulkanik (Cutscene Pembuka)
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "1. Guncangan di Tanah Payas",
            Mode = ObjectiveMode.Continue,
            Spawns = new List<Quest_Spawn> {
                new Quest_Spawn() {
                    prefab = caveBoulderPrefab,
                    Pos = new Vector2(45f, 18f),
                    DestroyOnFinish = false // Tetap ada sampai diledakkan di Stage 6
                }
            },
            Objectives = new List<Quest_Objective> {
                new O_Cutscene() {
                    ID = "PAYAS_01_CS_INTRO",
                    Name = "Mengawasi Goa Vulkanik",
                    Desc = "Amadi dan Mose mengamati goa yang tertutup akibat aktivitas vulkanik.",
                    CutsceneID = "CS_PAYAS_CAVE_WATCH"
                }
            }
        });

        // STAGE 2: Kembali ke Base & Diskusi dengan Mose
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "2. Kembali ke Base Klan",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_Discovery() {
                    ID = "PAYAS_02_BASE",
                    Name = "Menuju Base Utara",
                    Desc = "Kembali ke area latihan dan gubuk penyimpanan klan.",
                    NewZoneID = "ZONE_NORTH_CLAN_BASE"
                },
                new O_DialogEnd() {
                    ID = "PAYAS_02_DLG_MOSE",
                    Name = "Bicara dengan Mose",
                    Desc = "Diskusikan rencana pencarian sumber daya baru untuk peralatan perang klan.",
                    DialogID = "DLG_MOSE_BASE_PLAN"
                }
            }
        });

        // STAGE 3: Mengumpulkan Perlengkapan di Gudang & Basemen
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "3. Persiapan di Gudang",
            Mode = ObjectiveMode.And, // Bisa diambil dalam urutan bebas di gudang & basemen
            Objectives = new List<Quest_Objective> {
                new O_Collection() {
                    ID = "PAYAS_03_POTION",
                    Name = "Ambil Ramuan Obat",
                    Desc = "Ambil 2 botol ramuan obat dari dalam kotak di gudang.",
                    ItemID = "Healing Potion",
                    LimitProgress = 2
                },
                new O_Collection() {
                    ID = "PAYAS_03_EXPLOSIVE",
                    Name = "Ambil Unit Peledak",
                    Desc = "Turun ke basemen gudang dan ambil 2 unit peledak.",
                    ItemID = "Mining Explosive",
                    LimitProgress = 2
                },
                new O_Collection() {
                    ID = "PAYAS_03_TORCH",
                    Name = "Bawa Obor",
                    Desc = "Jangan lupa mengambil obor untuk menerangi bagian dalam goa.",
                    ItemID = "Explorer Torch",
                    LimitProgress = 1
                }
            }
        });

        // STAGE 4: Pemanasan di Arena Latihan (Ambil Pedang & Hancurkan 3 Dummy)
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "4. Pemanasan Fisik",
            Mode = ObjectiveMode.Continue,
            Spawns = new List<Quest_Spawn> {
                new Quest_Spawn() { prefab = swordInGroundPrefab, Pos = new Vector2(5f, 2f), DestroyOnFinish = true },
                new Quest_Spawn() { prefab = trainingDummyPrefab, Pos = new Vector2(8f, 3f), DestroyOnFinish = true },
                new Quest_Spawn() { prefab = trainingDummyPrefab, Pos = new Vector2(10f, 3f), DestroyOnFinish = true },
                new Quest_Spawn() { prefab = trainingDummyPrefab, Pos = new Vector2(12f, 3f), DestroyOnFinish = true }
            },
            Objectives = new List<Quest_Objective> {
                new O_DialogEnd() {
                    ID = "PAYAS_04_DLG_WARMUP",
                    Name = "Temui Mose di Luar Gudang",
                    Desc = "Beri tahu Mose bahwa perlengkapan sudah siap.",
                    DialogID = "DLG_MOSE_WARMUP"
                },
                new O_Interact() {
                    ID = "PAYAS_04_TAKE_SWORD",
                    Name = "Cabut Pedang Latihan",
                    Desc = "Ambil pedang yang tertancap di tanah arena latihan.",
                    InteractID = "PROP_GROUND_SWORD",
                    LimitProgress = 1
                },
                new O_DestroyProp() {
                    ID = "PAYAS_04_DUMMY",
                    Name = "Hancurkan Manekin Dummy",
                    Desc = "Hancurkan 3 unit dummy batu dan clay sebagai pemanasan.",
                    PropID = "PROP_CLAY_DUMMY",
                    LimitProgress = 3
                }
            }
        });

        // STAGE 5: Menerima Perisai dari Mose
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "5. Perlengkapan Tempur",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_DialogEnd() {
                    ID = "PAYAS_05_DLG_SHIELD",
                    Name = "Kembali ke Mose",
                    Desc = "Temui Mose setelah selesai pemanasan.",
                    DialogID = "DLG_MOSE_GIVE_SHIELD"
                },
                new O_Collection() {
                    ID = "PAYAS_05_SHIELD",
                    Name = "Terima Perisai Klan",
                    Desc = "Ambil perisai pertarungan yang diberikan oleh Mose.",
                    ItemID = "North Clan Shield",
                    LimitProgress = 1
                }
            }
        });

        // STAGE 6: Kembali ke Goa & Meledakkan Batu Penghalang
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "6. Membuka Jalan",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_Discovery() {
                    ID = "PAYAS_06_RETURN_CAVE",
                    Name = "Kembali ke Mulut Goa",
                    Desc = "Menuju kembali ke lubang goa yang tertutup bebatuan besar.",
                    NewZoneID = "ZONE_VOLCANIC_CAVE_ENTRANCE"
                },
                new O_DialogEnd() {
                    ID = "PAYAS_06_DLG_PLAN",
                    Name = "Meyakinkan Mose",
                    Desc = "Bicara dengan Mose sebelum memasang peledak.",
                    DialogID = "DLG_MOSE_AT_CAVE"
                },
                new O_Interact() {
                    ID = "PAYAS_06_PLANT_BOMB",
                    Name = "Pasang Peledak",
                    Desc = "Pasang unit peledak pada batu besar yang menyumbat pintu goa.",
                    InteractID = "PROP_CAVE_BOULDER",
                    LimitProgress = 1
                },
                new O_Cutscene() {
                    ID = "PAYAS_06_CS_EXPLOSION",
                    Name = "Ledakan Pembuka",
                    Desc = "Mundur ke jarak aman saat peledak menghancurkan batu penghalang.",
                    CutsceneID = "CS_PAYAS_CAVE_EXPLOSION"
                }
            }
        });

        // STAGE 7: Perintah untuk Mose & Bersiap Masuk Goa
        quest.Stages.Add(new Quest_Stage()
        {
            StageName = "7. Penjelajah Tunggal",
            Mode = ObjectiveMode.Continue,
            Objectives = new List<Quest_Objective> {
                new O_DialogEnd() {
                    ID = "PAYAS_07_DLG_ORDER",
                    Name = "Perintahkan Mose Kembali",
                    Desc = "Suruh Mose kembali ke base untuk melapor ke ketua klan.",
                    DialogID = "DLG_AMADI_ORDER_MOSE"
                },
                new O_SystemAct() {
                    ID = "PAYAS_07_SAVE",
                    Name = "Checkpoint Mulut Goa",
                    ActionTag = "SAVE_POINT"
                }
            }
        });

        return quest;
    }
}

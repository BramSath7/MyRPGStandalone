using System.Collections.Generic;
using UnityEngine;

public class S_Quest : MonoBehaviour
{
    public GameObject goblinPrefab;
    public GameObject altarPrefab;

    private void OnEnable() {

        // Contoh: QuestManager.Instance.AcceptQuest(mainQuest);
    }

    private Quest CreateCursedForestQuest() {
        return new Quest() {
            ID = "Q_MAIN_01",
            Title = "Bayangan di Hutan Gelap",
            Stages = new List<Quest_Stage>() {
                // STAGE 1: Eksplorasi & Bicara dengan NPC
                new Quest_Stage() {
                    StageName = "Penyelidikan Awal",
                    Objectives = new List<Quest_Objective> {
                        new O_Discovery() {
                            ID = "OBJ_01",
                            Name = "Masuki Hutan Gelap",
                            Desc = "Pergi ke perbatasan Hutan Gelap di sebelah timur desa.",
                            NewZoneID = "ZONE_DARK_FOREST",
                            LimitProgress = 1
                        },
                        new O_DialogEnd() {
                            ID = "OBJ_02",
                            Name = "Bicara dengan Penjaga Hutan",
                            Desc = "Tanyakan pada Ranger Aldric mengenai sumber kabut hitam.",
                            DialogID = "DLG_ALDRIC_INTRO",
                            LimitProgress = 1
                        }
                    }
                },

                // STAGE 2: Persiapan & Pertempuran (Spawn musuh + beberapa objective paralel)
                new Quest_Stage() {
                    StageName = "Penyergapan Goblin",
                    // Memunculkan musuh dan objek saat stage ini dimulai
                    Spawns = new List<Quest_Spawn> {
                        new Quest_Spawn() {
                            prefab = goblinPrefab,
                            Pos = new Vector2(12.5f, -4.0f),
                            Rot = Vector2.zero,
                            DestroyOnFinish = true
                        },
                        new Quest_Spawn() {
                            prefab = altarPrefab,
                            Pos = new Vector2(15.0f, -2.0f),
                            Rot = Vector2.zero,
                            DestroyOnFinish = false // Tetap ada setelah quest selesai
                        }
                    },
                    Objectives = new List<Quest_Objective> {
                        new O_Eliminate() {
                            ID = "OBJ_03",
                            Name = "Basmi Pengintai Goblin",
                            Desc = "Kalahkan 5 Goblin Scout yang menjaga area altar.",
                            MobID = "MOB_GOBLIN_SCOUT",
                            LimitProgress = 5
                        },
                        new O_Collection() {
                            ID = "OBJ_04",
                            Name = "Kumpulkan Batu Segel",
                            Desc = "Ambil 3 Dark Rune Stone yang dijatuhkan monster.",
                            ItemID = "Dark Rune Stone",
                            LimitProgress = 3
                        }
                    }
                },

                // STAGE 3: Bertahan Hidup & Cutscene Penutup
                new Quest_Stage() {
                    StageName = "Ritual Pemurnian",
                    Objectives = new List<Quest_Objective> {
                        new O_Survive() {
                            ID = "OBJ_05",
                            Name = "Lindungi Altar",
                            Desc = "Bertahan hidup selama 45 detik hingga ritual pemurnian selesai.",
                            LimitTime = 45f,
                            LimitProgress = 1
                        },
                        new O_Cutscene() {
                            ID = "OBJ_06",
                            Name = "Hancurnya Kutukan",
                            Desc = "Saksikan pemurnian Hutan Gelap.",
                            CutsceneID = "CS_FOREST_PURIFIED",
                            LimitProgress = 1
                        }
                    }
                }
            }
        };
    }
}

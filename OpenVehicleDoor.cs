// Decompiled with JetBrains decompiler
// Type: ClickDoors.ClickDoors
// Assembly: ClickDoors, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null
// MVID: 126C5E4A-7968-4C58-B4E5-85C1CBC76AC5
// Assembly location: C:\Users\clope\OneDrive\Desktop\closestdoor.dll

using GTA;
using GTA.Math;
using GTA.Native;
using System;
using System.Windows.Forms;

namespace ClickDoors
{
    public class ClickDoors : Script
    {
        private ScriptSettings config;
        private string key;
        private bool enable_anims;
        private bool can_execute = true;
        private Keys real_key;

        private int internalCounterBootShut = 0;
        private bool doAnimBootShut = false;
        private Vehicle doAnimBootVehicleShut = null;

        private int internalCounterBootOpen = 0;
        private bool doAnimBootOpen = false;
        private Vehicle doAnimBootVehicleOpen = null;

        private int internalCounterBonnetOpen = 0;
        private bool doAnimBonnetOpen = false;
        private Vehicle doAnimBonnetVehicleOpen = null;

        private int internalCounterBonnetClose = 0;
        private bool doAnimBonnetClose = false;
        private Vehicle doAnimBonnetVehicleClose = null;

        public ClickDoors()
        {
            KeyUp += OnKeyUp;
            Tick += OnTick;
            Interval = 10;

            config = ScriptSettings.Load("scripts\\OpenVehicleDoor.ini");
            key = config.GetValue("Controls", "DoorKey", "X");
            enable_anims = config.GetValue("Animations", "Enable", true);
            Enum.TryParse(key, out real_key);

            string[] animDicts = {
                "veh@low@front_ds@enter_exit",
                "veh@low@rear_ds@enter_exit",
                "veh@low@front_ps@enter_exit",
                "veh@low@rear_ps@enter_exit",
                "rcmnigel3_trunk",
                "rcmepsilonism8"
            };

            foreach (string dict in animDicts)
            {
                if (!Function.Call<bool>(Hash._0xD031A9162D01088C, dict))
                    Function.Call(Hash._0xD3BD40951412FEF6, dict);
            }
        }

        private Vehicle GetClosestVehicle()
        {
            Vehicle[] allVehicles = World.GetAllVehicles();
            Vehicle closest = null;
            double minDist = 100.0;

            foreach (Vehicle v in allVehicles)
            {
                float dist = Vector3.Distance(v.Position, Game.Player.Character.Position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = v;
                }
            }

            return minDist <= 6.0 ? closest : null;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (doAnimBootShut && (internalCounterBootShut += Interval) >= 1250)
            {
                if (doAnimBootVehicleShut != null)
                    Function.Call(Hash._0x93D9BD300D7789E5, doAnimBootVehicleShut, 5, false);
                internalCounterBootShut = 0;
                doAnimBootShut = false;
                can_execute = true;
            }

            if (doAnimBootOpen && (internalCounterBootOpen += Interval) >= 750)
            {
                if (doAnimBootVehicleOpen != null)
                    Function.Call(Hash._0x7C65DAC73C35C862, doAnimBootVehicleOpen, 5, false, false);
                internalCounterBootOpen = 0;
                doAnimBootOpen = false;
                can_execute = true;
            }

            if (doAnimBonnetOpen && (internalCounterBonnetOpen += Interval) >= 750)
            {
                if (doAnimBonnetVehicleOpen != null)
                    Function.Call(Hash._0x7C65DAC73C35C862, doAnimBonnetVehicleOpen, 4, false, false);
                internalCounterBonnetOpen = 0;
                doAnimBonnetOpen = false;
                can_execute = true;
            }

            if (doAnimBonnetClose && (internalCounterBonnetClose += Interval) >= 1250)
            {
                if (doAnimBonnetVehicleClose != null)
                    Function.Call(Hash._0x93D9BD300D7789E5, doAnimBonnetVehicleClose, 4, false);
                internalCounterBonnetClose = 0;
                doAnimBonnetClose = false;
                can_execute = true;
            }
        }

        private void OnKeyUp(object sender, KeyEventArgs e)
        {
            if (!Game.IsControlPressed(0, GTA.Control.Sprint) || e.KeyCode != real_key)
                return;

            if (Function.Call<bool>(Hash._0x997ABD671D25CA0B, Game.Player.Character, false))
            {
                Vehicle lastVehicle = Game.Player.LastVehicle;
                if (lastVehicle == null) return;

                int seatIndex = (int)Game.Player.Character.SeatIndex;
                if (seatIndex >= 0 && seatIndex <= 3)
                {
                    if (IsDoorLocked(lastVehicle, seatIndex))
                    {
                        UI.ShowSubtitle("That door is locked.");
                        return;
                    }

                    float doorAngle = Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, lastVehicle, seatIndex);
                    Function.Call(doorAngle >= 0.25f ? Hash._0x93D9BD300D7789E5 : Hash._0x7C65DAC73C35C862, lastVehicle, seatIndex, false, false);
                }
            }
            else if (can_execute)
            {
                Vehicle closestVehicle = GetClosestVehicle();
                if (closestVehicle == null || !closestVehicle.Exists()) return;

                string[] handles = { "handle_dside_f", "handle_dside_r", "handle_pside_f", "handle_pside_r", "bonnet", "boot" };
                string closestHandle = "";
                double minDist = 100.0;
                int closestIndex = -1;

                for (int i = 0; i < handles.Length; i++)
                {
                    int bone = Function.Call<int>(Hash._0xFB71170B7E76ACBA, closestVehicle, handles[i]);
                    if (bone == -1) continue;

                    Vector3 pos = Function.Call<Vector3>(Hash._0x44A8FCB8ED227738, closestVehicle, bone);
                    float dist = Vector3.Distance(pos, Game.Player.Character.Position);
                    if (dist < minDist)
                    {
                        minDist = dist;
                        closestHandle = handles[i];
                        closestIndex = i;
                    }
                }

                if (minDist > 1.5 || closestHandle == "") return;

                int doorIndex = closestIndex;
                if (IsDoorLocked(closestVehicle, doorIndex))
                {
                    UI.ShowSubtitle("That door is locked.");
                    return;
                }

                float angle = Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, closestVehicle, doorIndex);

                Action<string, string, float> playAnimAndToggle = (dict, anim, headingOffset) =>
                {
                    Game.Player.Character.Heading = closestVehicle.Heading + headingOffset;
                    Game.Player.Character.Task.PlayAnimation(dict, anim, 4f, -1, AnimationFlags.None);
                };

                switch (closestHandle)
                {
                    case "handle_dside_f":
                        playAnimAndToggle("veh@low@front_ds@enter_exit", angle >= 0.25f ? "d_close_out" : "d_open_out", angle >= 0.25f ? 0f : -90f);
                        Function.Call(angle >= 0.25f ? Hash._0x93D9BD300D7789E5 : Hash._0x7C65DAC73C35C862, closestVehicle, doorIndex, false, false);
                        break;

                    case "handle_dside_r":
                        playAnimAndToggle("veh@low@rear_ds@enter_exit", angle >= 0.25f ? "d_close_out" : "d_open_out", angle >= 0.25f ? 0f : -90f);
                        Function.Call(angle >= 0.25f ? Hash._0x93D9BD300D7789E5 : Hash._0x7C65DAC73C35C862, closestVehicle, doorIndex, false, false);
                        break;

                    case "handle_pside_f":
                        playAnimAndToggle("veh@low@front_ps@enter_exit", angle >= 0.25f ? "d_close_out" : "d_open_out", angle >= 0.25f ? 0f : 90f);
                        Function.Call(angle >= 0.25f ? Hash._0x93D9BD300D7789E5 : Hash._0x7C65DAC73C35C862, closestVehicle, doorIndex, false, false);
                        break;

                    case "handle_pside_r":
                        playAnimAndToggle("veh@low@rear_ps@enter_exit", angle >= 0.25f ? "d_close_out" : "d_open_out", angle >= 0.25f ? 0f : 90f);
                        Function.Call(angle >= 0.25f ? Hash._0x93D9BD300D7789E5 : Hash._0x7C65DAC73C35C862, closestVehicle, doorIndex, false, false);
                        break;

                    case "bonnet":
                        Game.Player.Character.Heading = closestVehicle.Heading - 180f;
                        if (angle >= 0.25f)
                        {
                            Game.Player.Character.Task.PlayAnimation("rcmepsilonism8", "bag_handler_close_trunk_walk_left", 4f, 2500, AnimationFlags.None);
                            doAnimBonnetVehicleClose = closestVehicle;
                            doAnimBonnetClose = true;
                        }
                        else
                        {
                            Game.Player.Character.Task.PlayAnimation("rcmnigel3_trunk", "out_trunk_trevor", 4f, 2500, AnimationFlags.None);
                            doAnimBonnetVehicleOpen = closestVehicle;
                            doAnimBonnetOpen = true;
                        }
                        can_execute = false;
                        break;

                    case "boot":
                        Game.Player.Character.Heading = closestVehicle.Heading;
                        if (angle >= 0.25f)
                        {
                            Game.Player.Character.Task.PlayAnimation("rcmepsilonism8", "bag_handler_close_trunk_walk_left", 4f, 2500, AnimationFlags.None);
                            doAnimBootVehicleShut = closestVehicle;
                            doAnimBootShut = true;
                        }
                        else
                        {
                            Game.Player.Character.Task.PlayAnimation("rcmnigel3_trunk", "out_trunk_trevor", 4f, 2500, AnimationFlags.None);
                            doAnimBootVehicleOpen = closestVehicle;
                            doAnimBootOpen = true;
                        }
                        can_execute = false;
                        break;
                }
            }
        }

        private bool IsDoorLocked(Vehicle vehicle, int doorIndex)
        {
            return Function.Call<bool>(Hash._0x25BC98A59C2EA962, vehicle, doorIndex);
        }
    }
}


                        /*
                        private void OnKeyUp(object sender, KeyEventArgs e)
                        {
                            if (!Game.IsControlPressed(0, GTA.Control.Sprint))
                                return;

                            if (e.KeyCode != this.real_key)
                                return;
                            if (Function.Call<bool>(Hash._0x997ABD671D25CA0B, new InputArgument[2]
                            {
                        (InputArgument) Game.Player.Character,
                        (InputArgument) false
                            }))
                            {
                                Vehicle lastVehicle = Game.Player.LastVehicle;
                                if ((Entity)lastVehicle != (Entity)null)
                                {
                                    if (Game.Player.Character.SeatIndex == VehicleSeat.Driver)
                                    {
                                        if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                        {
                              (InputArgument) lastVehicle,
                              (InputArgument) 0
                                        }) >= 0.25)
                                            Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 0,
                                (InputArgument) false
                                            });
                                        else
                                            Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 0,
                                (InputArgument) false,
                                (InputArgument) false
                                            });
                                    }
                                    if (Game.Player.Character.SeatIndex == VehicleSeat.LeftRear)
                                    {
                                        if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                        {
                              (InputArgument) lastVehicle,
                              (InputArgument) 2
                                        }) >= 0.25)
                                            Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 2,
                                (InputArgument) false
                                            });
                                        else
                                            Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 2,
                                (InputArgument) false,
                                (InputArgument) false
                                            });
                                    }
                                    else if (Game.Player.Character.SeatIndex == VehicleSeat.Passenger)
                                    {
                                        if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                        {
                              (InputArgument) lastVehicle,
                              (InputArgument) 1
                                        }) >= 0.25)
                                            Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 1,
                                (InputArgument) false
                                            });
                                        else
                                            Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 1,
                                (InputArgument) false,
                                (InputArgument) false
                                            });
                                    }
                                    else if (Game.Player.Character.SeatIndex == VehicleSeat.RightRear)
                                    {
                                        if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                        {
                              (InputArgument) lastVehicle,
                              (InputArgument) 3
                                        }) >= 0.25)
                                            Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 3,
                                (InputArgument) false
                                            });
                                        else
                                            Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                            {
                                (InputArgument) lastVehicle,
                                (InputArgument) 3,
                                (InputArgument) false,
                                (InputArgument) false
                                            });
                                    }
                                }
                            }
                            else if (this.can_execute)
                            {
                                Vehicle closestVehicle = this.GetClosestVehicle();
                                if ((Entity)closestVehicle != (Entity)null && closestVehicle.Exists())
                                {
                                    string[] strArray = new string[6]
                                    {
                            "handle_dside_f",
                            "handle_dside_r",
                            "handle_pside_f",
                            "handle_pside_r",
                            "bonnet",
                            "boot"
                                    };
                                    string str1 = "";
                                    double num1 = 100.0;
                                    foreach (string str2 in strArray)
                                    {
                                        int num2 = Function.Call<int>(Hash._0xFB71170B7E76ACBA, new InputArgument[2]
                                        {
                              (InputArgument) closestVehicle,
                              (InputArgument) str2
                                        });
                                        if (num2 != -1)
                                        {
                                            float num3 = Vector3.Distance(Function.Call<Vector3>(Hash._0x44A8FCB8ED227738, new InputArgument[2]
                                            {
                                (InputArgument) closestVehicle,
                                (InputArgument) num2
                                            }), Game.Player.Character.Position);
                                            if ((double)num3 < num1)
                                            {
                                                num1 = (double)num3;
                                                str1 = str2;
                                            }
                                        }
                                    }
                                    const double proximityThreshold = 1.5;

                                    if (num1 <= proximityThreshold)
                                    {
                                        switch (str1)
                                        {
                                            case "handle_dside_f":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 0
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("veh@low@front_ds@enter_exit", "d_close_out", 4f, -1, AnimationFlags.None);
                                                    Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                                    {
                                    (InputArgument) closestVehicle,
                                    (InputArgument) 0,
                                    (InputArgument) false
                                                    });
                                                    break;
                                                }
                                                Game.Player.Character.Heading = closestVehicle.Heading - 90f;
                                                Game.Player.Character.Task.PlayAnimation("veh@low@front_ds@enter_exit", "d_open_out", 4f, -1, AnimationFlags.None);
                                                Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 0,
                                  (InputArgument) false,
                                  (InputArgument) false
                                                });
                                                break;
                                            case "handle_dside_r":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 2
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("veh@low@front_ds@enter_exit", "d_close_out", 4f, -1, AnimationFlags.None);
                                                    Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                                    {
                                    (InputArgument) closestVehicle,
                                    (InputArgument) 2,
                                    (InputArgument) false
                                                    });
                                                    break;
                                                }
                                                Game.Player.Character.Heading = closestVehicle.Heading - 90f;
                                                Game.Player.Character.Task.PlayAnimation("veh@low@front_ds@enter_exit", "d_open_out", 4f, -1, AnimationFlags.None);
                                                Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 2,
                                  (InputArgument) false,
                                  (InputArgument) false
                                                });
                                                break;
                                            case "handle_pside_f":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 1
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("veh@low@front_ps@enter_exit", "d_close_out", 4f, -1, AnimationFlags.None);
                                                    Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                                    {
                                    (InputArgument) closestVehicle,
                                    (InputArgument) 1,
                                    (InputArgument) false
                                                    });
                                                    break;
                                                }
                                                Game.Player.Character.Heading = closestVehicle.Heading + 90f;
                                                Game.Player.Character.Task.PlayAnimation("veh@low@front_ps@enter_exit", "d_open_out", 4f, -1, AnimationFlags.None);
                                                Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 1,
                                  (InputArgument) false,
                                  (InputArgument) false
                                                });
                                                break;
                                            case "handle_pside_r":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 3
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("veh@low@front_ps@enter_exit", "d_close_out", 4f, -1, AnimationFlags.None);
                                                    Function.Call(Hash._0x93D9BD300D7789E5, new InputArgument[3]
                                                    {
                                    (InputArgument) closestVehicle,
                                    (InputArgument) 3,
                                    (InputArgument) false
                                                    });
                                                    break;
                                                }
                                                Game.Player.Character.Heading = closestVehicle.Heading + 90f;
                                                Game.Player.Character.Task.PlayAnimation("veh@low@front_ps@enter_exit", "d_open_out", 4f, -1, AnimationFlags.None);
                                                Function.Call(Hash._0x7C65DAC73C35C862, new InputArgument[4]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 3,
                                  (InputArgument) false,
                                  (InputArgument) false
                                                });
                                                break;
                                            case "bonnet":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 4
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading - 180f;
                                                    Game.Player.Character.Task.PlayAnimation("rcmepsilonism8", "bag_handler_close_trunk_walk_left", 4f, 2500, AnimationFlags.None);
                                                    this.doAnimBonnetVehicleClose = closestVehicle;
                                                    this.doAnimBonnetClose = true;
                                                    this.can_execute = false;
                                                    break;
                                                }
                                                Game.Player.Character.Heading = closestVehicle.Heading - 180f;
                                                Game.Player.Character.Task.PlayAnimation("rcmnigel3_trunk", "out_trunk_trevor", 4f, 2500, AnimationFlags.None);
                                                this.doAnimBonnetVehicleOpen = closestVehicle;
                                                this.doAnimBonnetOpen = true;
                                                this.can_execute = false;
                                                break;
                                            case "boot":
                                                if ((double)Function.Call<float>(Hash._0xFE3F9C29F7B32BD5, new InputArgument[2]
                                                {
                                  (InputArgument) closestVehicle,
                                  (InputArgument) 5
                                                }) >= 0.25)
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("rcmepsilonism8", "bag_handler_close_trunk_walk_left", 4f, 2500, AnimationFlags.None);
                                                    this.doAnimBootVehicleShut = closestVehicle;
                                                    this.doAnimBootShut = true;
                                                    this.can_execute = false;
                                                }
                                                else
                                                {
                                                    Game.Player.Character.Heading = closestVehicle.Heading;
                                                    Game.Player.Character.Task.PlayAnimation("rcmnigel3_trunk", "out_trunk_trevor", 4f, 2500, AnimationFlags.None);
                                                    this.doAnimBootVehicleOpen = closestVehicle;
                                                    this.doAnimBootOpen = true;
                                                    this.can_execute = false;
                                                }
                                                break;
                                        }
                                    }
                                }
                            }
                        }
                        */
               
           

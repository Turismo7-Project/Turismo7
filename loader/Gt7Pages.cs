// FEAT-GTS-290: what only Gran Turismo 7 has in the unified launcher: its Display, Graphics and
// Controls pages (ControlsPage.cs), Online and Account (Online.cs), its Set up (GT7Setup.cs, the Offline
// mode patch) and how it starts GT7.exe.
// SPDX-License-Identifier: GPL-2.0-only

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Turismo7
{
    partial class LoaderForm
    {
        /// GT7's Display, Graphics, Controls, Online and Account pages, as ryGT7's launcher had them (the
        /// Game, Shaders, About and Advanced pages are both games'; Turismo7Launcher.cs). Returns what to run
        /// after Rowify (the Graphics rows it replaced are shown or hidden again).
        Action BuildGt7Pages(TableLayoutPanel graphicsPage, TableLayoutPanel pro, TableLayoutPanel upscaling, TableLayoutPanel frameGen)
        {
            // ---- Graphics

            // Sparks, tire smoke and other effects are always on; an older launcher could have
            // turned them off in the config.
            if (!ReadSetting("GPU", "particle_effects", true))
            {
                try { WriteSetting("GPU", "particle_effects", true); } catch { }
            }
            // Upscaling: one method at a time, scaling the game's 1920x1080 picture. AMD FSR 1 is
            // shadGT's own pass; FSR 3.1 goes through amd_fidelityfx_vk.dll (part of the release);
            // NVIDIA DLSS goes through Streamline (sl.dlss.dll and nvngx_dlss.dll in the dlss folder,
            // which the Download button fetches from NVIDIA's GitHub; DlssDownload.cs), or a
            // self-built ryGT_dlss.dll when Streamline's DLSS plugin is absent. Settings:
            // GPU.fsr_enabled, fsr3_enabled, dlss_enabled, rcas_enabled and upscale_quality (the game
            // gets the last as SHADGT_UPSCALE_QUALITY).
            bool fsr3Installed = File.Exists(Path.Combine(root, "amd_fidelityfx_vk.dll"));
            string dlssDir = Path.Combine(root, "dlss");
            Func<string, DarkComboBox, Label, FlowLayoutPanel> comboRow = (text, combo, note) =>
            {
                var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 0), WrapContents = false };
                row.Controls.Add(new Label { Text = text, AutoSize = false, Width = 110, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
                row.Controls.Add(combo);
                return row;
            };
            Func<Label> noteLabel = () => new Label
            {
                AutoSize = true, MaximumSize = new Size(860, 0), BackColor = Color.Transparent, ForeColor = Dark.DimText,
                Tag = "heading", Margin = new Padding(2, 2, 0, 4)
            };
            var method = new DarkComboBox { Name = "UpscalingMethod", DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            method.Items.AddRange(new object[] { "Off", "AMD FSR 1", "AMD FSR 3.1", "NVIDIA DLSS" });
            var methodNote = noteLabel();
            methodNote.Name = "ImageQualityGuide";

            upscaling.Controls.Add(methodNote);
            // Like the frame generation advice below: an accent line while NVIDIA DLSS is selected.
            var dlssAdvice = noteLabel();
            dlssAdvice.Name = "DlssAdvice";
            dlssAdvice.ForeColor = Dark.AccentText;
            dlssAdvice.Visible = false;
            upscaling.Controls.Add(dlssAdvice);
            // FIX-RT-168: an accent line while AMD FSR is the method, until the FSR crashes are fixed.
            var fsrAdvice = noteLabel();
            fsrAdvice.ForeColor = Dark.AccentText;
            fsrAdvice.Text = FsrCrashAdvice;
            fsrAdvice.Visible = false;
            upscaling.Controls.Add(fsrAdvice);
            // FEAT-GT7-180: shown when a configuration saved before has both NVIDIA DLSS and the PS4 Pro
            // 3200 x 1800 picture on (see the PS4 Pro mode section).
            var methodProWarning = noteLabel();
            methodProWarning.ForeColor = Dark.AccentText;
            methodProWarning.Visible = false;
            upscaling.Controls.Add(methodProWarning);

            // Quality: the size the upscaler scales to. The game always draws 1920x1080, so a mode
            // picks the output (the picture times 1.5, 1.72, 2 or 3), which is then fitted to the
            // window; Auto scales straight to the window (ryty_upscale.h in the renderer).
            var qualityKeys = RenderResolution.DlssModes;
            var qualityScales = new[] { 0.0, 1.0, 1.5, 1.0 / 0.58, 2.0, 3.0 };
            var quality = new DarkComboBox { Name = "UpscalingQuality", DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            quality.Items.AddRange(new object[] { "Auto (window size)", "Native (anti-aliasing only)", "Quality", "Balanced", "Performance", "Ultra Performance" });
            quality.SelectedIndex = Math.Max(0, Array.IndexOf(qualityKeys, ReadStringSetting("GPU", "upscale_quality", "auto")));
            var qualityNote = noteLabel();
            upscaling.Controls.Add(comboRow("Quality", quality, qualityNote));
            upscaling.Controls.Add(qualityNote);
            var rcas = AddOption(upscaling, "Sharpening (FSR)", "GPU", "rcas_enabled", true);

            // FEAT-GT7-181: the texture detail of the renderer's temporal DLSS (DLSS-GT7-002 there). With DLSS
            // the game still draws 1920x1080 and picks its texture levels for that size, so the renderer reads
            // them finer: log2(render / output) - 1 levels, as NVIDIA's DLSS guide asks. The amount follows the
            // size DLSS scales to: -2 to 3840x2160, about -1.4 to 2560x1440, nothing when the picture is not
            // enlarged (a 1080p window, the Native quality). Some may find it too sharp (fine textures can
            // shimmer in motion): Reduced drops the -1, Off the whole bias. The note gives the levels for the
            // chosen quality. GPU.dlss_texture_detail (full, reduced, off); the game gets it as
            // RYGT_DLSS_TEMPORAL_MIP_BIAS and RYGT_DLSS_TEMPORAL_MIP_EXTRA. The row only shows where the renderer
            // applies the bias: NVIDIA DLSS through Streamline (sl.dlss.dll), no frame generation (temporal DLSS
            // is off with it), and a renderer that reads those switches (an older one would ignore the setting).
            var detailKeys = new[] { "full", "reduced", "off" };
            var detail = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            detail.Items.AddRange(new object[] { "Full (recommended)", "Reduced", "Off" });
            detail.SelectedIndex = Math.Max(0, Array.IndexOf(detailKeys, ReadStringSetting("GPU", "dlss_texture_detail", "full")));
            var detailNote = noteLabel();
            var detailRow = comboRow("Texture detail", detail, detailNote);
            upscaling.Controls.Add(detailRow);
            upscaling.Controls.Add(detailNote);
            bool detailKnown = RendererReads("RYGT_DLSS_TEMPORAL_MIP_EXTRA");
            bool guestDlssKnown = RendererReads("RYGT_DLSS_OUTPUT_SIZE");
            // FEAT-RT-041: FSR 3.1 draws the scene below the output too, with the same quality modes.
            bool guestFsrKnown = guestDlssKnown && RendererReads("RYGT_FSR_GUEST_OUTPUT");

            // NVIDIA files: the Download button, the status of what is there, and Add from a folder.
            var dlssStatus = noteLabel();
            dlssStatus.Margin = new Padding(0, 2, 0, 2);
            var dlssButtons = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 8, 0, 0), WrapContents = false };
            downloadDlss = new Button { Text = "Download NVIDIA DLSS " + DlssDownload.DlssVersion, AutoSize = true, Margin = new Padding(0, 0, 6, 0) };
            addDlss = new Button { Text = "Add from a folder...", AutoSize = true, Margin = new Padding(0) };
            dlssButtons.Controls.Add(downloadDlss);
            dlssButtons.Controls.Add(addDlss);
            upscaling.Controls.Add(dlssButtons);
            upscaling.Controls.Add(dlssStatus);

            // Frame generation: one at a time, AMD's (any GPU, about 2x) or NVIDIA's (RTX 40 and
            // newer, Windows' hardware-accelerated GPU scheduling on; 2x-6x, the multiplier is
            // GPU.dlssg_frames, which the renderer gets as SHADGT_DLSSG_FRAMES). Settings:
            // GPU.framegen_enabled, dlssg_enabled.
            var fg = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            fg.Items.AddRange(new object[] { "Off", "AMD FSR 3.1 (any GPU)", "NVIDIA DLSS (RTX 40+)" });
            var fgNote = noteLabel();
            fg.Name="GraphicsGeneration";
            // FEAT-GT7-180: shown, in the warning colour, while NVIDIA DLSS frame generation is the method.
            var fgAdvice = noteLabel();
            fgAdvice.ForeColor = Dark.AccentText;
            fgAdvice.Text = "Not recommended for now: in our tests the game ran smoother without NVIDIA DLSS frame generation.";
            fgAdvice.Visible = false;
            frameGen.Controls.Add(fgAdvice);
            var mult = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            mult.Items.AddRange(new object[] { "2x", "3x (RTX 50)", "4x (RTX 50)", "5x (RTX 50)", "6x (RTX 50)" });
            mult.SelectedIndex = Math.Max(1, Math.Min(5, ReadIntSetting("GPU", "dlssg_frames", 1))) - 1;
            var multRow = comboRow("Multiplier", mult, null);
            frameGen.Controls.Add(multRow);
            frameGen.Controls.Add(fgNote);

            Action proDlssRefresh;
            var checkerboard = AddProSettings(pro, () => method.SelectedIndex == 3, methodProWarning, out proDlssRefresh);

            bool loading = true;
            Func<string, bool> has = name => File.Exists(Path.Combine(dlssDir, name));
            Func<bool> hasPlugin = () => File.Exists(DistributionTools.DlssPlugin(dlssDir));
            // FIX-RT-339. Refresh on a device change, including already constructed pages.
            var selectedAdapter=PreviewAdapter(root);
            Func<bool> filesSR = () => has("nvngx_dlss.dll") && ((has("sl.interposer.dll") && has("sl.common.dll") && has("sl.dlss.dll")) || hasPlugin());
            Func<bool> filesFG = () => has("sl.interposer.dll") && has("sl.common.dll") && has("sl.dlss_g.dll") && has("nvngx_dlssg.dll");
            Func<bool> dlssReady = () => CanUseDlss(selectedAdapter) && filesSR();
            Func<bool> dlssgReady = () => CanUseGeneration(selectedAdapter) && filesFG();
            Func<bool,string> issue = generation => DlssIssue(selectedAdapter,generation,generation?filesFG():filesSR(),state.Language);

            Action save = delegate
            {
                if (loading) return;
                try
                {
                    int m = method.SelectedIndex;
                    WriteSetting("GPU", "fsr_enabled", m == 1 || m == 2);
                    if (m == 1 || m == 2) WriteSetting("GPU", "fsr3_enabled", m == 2);
                    WriteSetting("GPU", "dlss_enabled", m == 3);
                    WriteSetting("GPU", "upscale_quality", qualityKeys[Math.Max(0, quality.SelectedIndex)]);
                    WriteSetting("GPU", "framegen_enabled", fg.SelectedIndex == 1);
                    WriteSetting("GPU", "dlssg_enabled", fg.SelectedIndex == 2);
                    if (fg.SelectedIndex == 2) WriteSetting("GPU", "dlssg_frames", mult.SelectedIndex + 1);
                }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            Action refresh = delegate
            {
                bool dlssOk = dlssReady(), dlssgOk = dlssgReady();
                int m = method.SelectedIndex;
                bool fsrScene = m == 2 && guestFsrKnown && fsr3Installed;
                string autoLabel = m == 3 || fsrScene ? RenderResolution.DlssLabels[0] : "Auto (window size)";
                if (!Equals(quality.Items[0], autoLabel)) quality.Items[0] = autoLabel;
                string nativeLabel = m == 3 ? DlaaLabel : "Native (anti-aliasing only)";
                if (!Equals(quality.Items[1], nativeLabel)) quality.Items[1] = nativeLabel;
                methodNote.Text = m == 0 ? Native4kGuide
                                : m == 1 ? "Any GPU. Light and simple."
                                : m == 2 ? (fsr3Installed ? "Any GPU. Sharper than FSR 1." : "Needs amd_fidelityfx_vk.dll next to Gran Turismo 7.exe.")
                                : dlssOk && quality.SelectedIndex == 1 ? DlaaGuide
                                : dlssOk ? UseDlssGuide
                                         : issue(false);
                dlssAdvice.Text = m == 3 ? DlssAdvice : "";
                dlssAdvice.Visible = m == 3;
                fsrAdvice.Visible = m == 1 || m == 2;
                bool scaler = m == 2 || m == 3;
                quality.Enabled = scaler && PlusAA(k=>ReadIntSetting("GPU",k,0))==0;
                int q = Math.Max(0, quality.SelectedIndex);
                if (!scaler)
                    qualityNote.Text = m == 1 ? "FSR 1 always scales to the window size." : "Pick FSR 3.1 or DLSS to choose a quality.";
                else if (m == 3)
                    qualityNote.Text = DlssModeGuide(q);
                else if (fsrScene)
                    qualityNote.Text = q == 1 ? "FSR 3.1 anti-aliases the scene at the full render resolution."
                                              : DlssModeGuide(q).Replace("DLAA", "FSR 3.1 native anti-aliasing");
                else if (q == 0)
                    qualityNote.Text = "Auto targets the window size (1920 × 1080 " + Dark.Arrow + " 3840 × 2160 in a 4K window).";
                else
                {
                    int w = (int)Math.Round(1920 * qualityScales[q]), h = (int)Math.Round(1080 * qualityScales[q]);
                    qualityNote.Text = q == 1 ? "Input and output have the same dimensions."
                                              : "Base PS4 renders at 1920 × 1080 and reconstructs to " + w + " × " + h + ".";
                }
                rcas.Visible = m == 1 || m == 2;
                // FEAT-GT7-181 (the row on screen is the list's parent, as for the multiplier below).
                bool detailShown = m == 3 && detailKnown && fg.SelectedIndex == 0 && has("sl.dlss.dll") &&
                    !(guestDlssKnown && hasPlugin() && (SavedProMode() == "off" || SavedProMode() == "1080p") &&
                      !ReadSetting("GPU", "hdr_allowed", false) && Environment.GetEnvironmentVariable("RYGT_DLSS_GUEST_OUTPUT") != "0");
                (detail.Parent ?? detailRow).Visible = detailShown;
                detailNote.Visible = detailShown;
                int d = Math.Max(0, detail.SelectedIndex);
                // How many levels finer: how much DLSS enlarges the picture (log2 of the scale), plus one for
                // Full. With Auto the scale is the window's, which the launcher does not know: two examples.
                Func<double, string> levels = value =>
                {
                    string text = value.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
                    return text + (text == "1" ? " level" : " levels");
                };
                double enlarged = q >= 2 ? Math.Log(qualityScales[q], 2) : 0;
                if (d == 2)
                    detailNote.Text = "Textures as the game reads them at 1920 x 1080: the softest, nothing added.";
                else if (q == 1)
                    detailNote.Text = "DLAA uses the native texture detail.";
                else if (d == 0)
                    detailNote.Text = "Textures are read finer, one level for each doubling of the picture by DLSS plus one more, as NVIDIA advises: " +
                                      (q == 0 ? "about 1.4 levels in a 2560 x 1440 window, 2 in a 3840 x 2160 one, none at 1920 x 1080. "
                                              : levels(enlarged + 1) + " at this quality. ") +
                                      "The sharpest; fine textures can shimmer in motion. It comes on top of Texture sharpness: with Full, leave that on Game default.";
                else
                    detailNote.Text = "One level less than Full: " +
                                      (q == 0 ? "about 0.4 levels in a 2560 x 1440 window, 1 in a 3840 x 2160 one, none at 1920 x 1080. "
                                              : levels(enlarged) + " at this quality. ") +
                                      "A little softer, less shimmer. It comes on top of Texture sharpness.";
                fgNote.Text = fg.SelectedIndex == 0 ? "Off: the game's own frame rate."
                            : fg.SelectedIndex == 1 ? (fsr3Installed ? "About 2x the frames on any GPU." : "Needs amd_fidelityfx_vk.dll next to Gran Turismo 7.exe.")
                            : dlssgOk ? "Generated frames between game frames. RTX 40 or newer."
                                      : issue(true);
                // The launcher turns the label + list rows into SettingRows (Rowify), so the row on
                // screen is the list's parent, not multRow.
                (mult.Parent ?? multRow).Visible = fg.SelectedIndex == 2;
                // FIX-RT-168: AMD FSR frame generation gets the FSR crash advice.
                fgAdvice.Text = fg.SelectedIndex == 1 ? FsrCrashAdvice
                              : "Not recommended for now: in our tests the game ran smoother without NVIDIA DLSS frame generation.";
                fgAdvice.Visible = fg.SelectedIndex == 1 || fg.SelectedIndex == 2;
                dlssStatus.Text = "DLSS SR — " + issue(false) + "   /   DLSS FG — " + issue(true)
                    + (has("nvngx_dlss.dll") ? "   ·   DLSS " + FileVersion(Path.Combine(dlssDir,"nvngx_dlss.dll")) : "")
                    + (has("sl.interposer.dll") ? "   ·   Streamline " + FileVersion(Path.Combine(dlssDir,"sl.interposer.dll")) : "");
                proDlssRefresh(); // FEAT-GT7-180
            };
            Action load = delegate
            {
                loading = true;
                bool dlssOn = ReadSetting("GPU", "dlss_enabled", false) && dlssReady();
                bool fsrOn = ReadSetting("GPU", "fsr_enabled", false);
                method.SelectedIndex = dlssOn ? 3 : !fsrOn ? 0 : ReadSetting("GPU", "fsr3_enabled", true) && fsr3Installed ? 2 : 1;
                bool dlssgOn = ReadSetting("GPU", "dlssg_enabled", false) && dlssgReady();
                fg.SelectedIndex = dlssgOn ? 2 : ReadSetting("GPU", "framegen_enabled", false) && fsr3Installed ? 1 : 0;
                loading = false;
                refresh();
            };
            Action refreshDlss = delegate {
                selectedAdapter=PreviewAdapter(root);
                if(refreshExperimentalAdapter!=null)refreshExperimentalAdapter(selectedAdapter);
                load();
            };
            refreshGt7Adapter=refreshDlss;
            method.Disposed += delegate { if(refreshGt7Adapter==refreshDlss) refreshGt7Adapter=null; };
            int lastMethod = -1, lastFg = -1;
            method.SelectedIndexChanged += delegate
            {
                if (!loading && method.SelectedIndex == 3) selectedAdapter=PreviewAdapter(root);
                if (!loading && ((method.SelectedIndex == 3 && !dlssReady()) || (method.SelectedIndex == 2 && !fsr3Installed)))
                {
                    MessageBox.Show(this, method.SelectedIndex == 3
                        ? issue(false)
                        : "FSR 3.1 needs amd_fidelityfx_vk.dll next to Gran Turismo 7.exe.");
                    loading=true; try { method.SelectedIndex = Math.Max(0, lastMethod); } finally { loading=false; } refresh();
                    return;
                }
                // FEAT-GT7-180: not with the PS4 Pro 3200 x 1800 picture (unless a saved configuration already
                // has both: lastMethod is then DLSS, and the warnings say so).
                if (!loading && method.SelectedIndex == 3 && lastMethod != 3 && checkerboard.Checked && !NativeWideActive())
                {
                    MessageBox.Show(this, CheckerboardWarning + " " + UseDlssGuide, "PS4 Pro and DLSS");
                    loading=true; try { method.SelectedIndex = Math.Max(0, lastMethod); } finally { loading=false; } refresh();
                    return;
                }
                if(!loading && method.SelectedIndex==2 && lastMethod!=2) WriteSetting("GPU","t7_wide",4);
                lastMethod = method.SelectedIndex;
                save();
                refresh();
                refreshSceneChoice();
            };
            quality.SelectedIndexChanged += delegate { if(!loading && method.SelectedIndex==2)WriteSetting("GPU","t7_wide",4); save(); refresh(); refreshSceneChoice(); };
            detail.SelectedIndexChanged += delegate
            {
                try { WriteSetting("GPU", "dlss_texture_detail", detailKeys[Math.Max(0, detail.SelectedIndex)]); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
                refresh();
            };
            fg.SelectedIndexChanged += delegate
            {
                if (!loading && fg.SelectedIndex == 2) selectedAdapter=PreviewAdapter(root);
                if (!loading && ((fg.SelectedIndex == 2 && !dlssgReady()) || (fg.SelectedIndex == 1 && !fsr3Installed)))
                {
                    MessageBox.Show(this, fg.SelectedIndex == 2
                        ? issue(true)
                        : "FSR frame generation needs amd_fidelityfx_vk.dll next to Gran Turismo 7.exe.");
                    loading=true; try { fg.SelectedIndex = Math.Max(0, lastFg); } finally { loading=false; } refresh();
                    return;
                }
                lastFg = fg.SelectedIndex;
                save();
                refresh();
            };
            mult.SelectedIndexChanged += delegate { save(); };
            load();
            lastMethod = method.SelectedIndex;
            lastFg = fg.SelectedIndex;
            addDlss.Click += delegate
            {
                // The game keeps the DLSS files open while it runs (#61).
                var games = GameInfo.GT7.Running(); // FEAT-RT-082: either name
                bool gameRunning = games.Length != 0;
                foreach (var process in games) process.Dispose();
                if (gameRunning)
                {
                    MessageBox.Show(this, "Close GT7 before adding or replacing the DLSS files.");
                    return;
                }
                using (var dialog = new FolderBrowserDialog
                {
                    Description = "Pick the folder with your NVIDIA DLSS files: nvngx_dlss.dll and Streamline's " +
                                  "sl.*.dll for upscaling; for frame generation also nvngx_dlssg.dll and " +
                                  "NvLowLatencyVk.dll (from NVIDIA's DLSS and Streamline SDKs)."
                })
                {
                    if (dialog.ShowDialog(this) != DialogResult.OK) return;
                    var names = new[] { "nvngx_dlss.dll", "nvngx_dlssg.dll", "sl.interposer.dll", "sl.common.dll",
                                        "sl.dlss.dll", "sl.dlss_g.dll", "sl.reflex.dll", "sl.pcl.dll", "NvLowLatencyVk.dll" };
                    string report = CopyDlssFiles(dialog.SelectedPath, names, dlssDir);
                    refreshDlss();
                    MessageBox.Show(this, report);
                }
            };
            // Download NVIDIA DLSS: NVIDIA's DLSS and Streamline files from NVIDIA's GitHub, pinned
            // versions checked by SHA-256 and NVIDIA's signature (DlssDownload.cs); no admin rights.
            downloadDlss.Click += delegate
            {
                var games = GameInfo.GT7.Running(); // FEAT-RT-082: either name
                bool gameRunning = games.Length != 0;
                foreach (var process in games) process.Dispose();
                if (gameRunning)
                {
                    MessageBox.Show(this, "Close GT7 before downloading the DLSS files.");
                    return;
                }
                if (MessageBox.Show(this,
                        "Download NVIDIA DLSS " + DlssDownload.DlssVersion + " and Streamline " + DlssDownload.StreamlineVersion +
                        " (about 70 MB) into the dlss folder?\n\n" +
                        "From: NVIDIA's own GitHub repositories (github.com/NVIDIA/DLSS and github.com/NVIDIA-RTX/Streamline). " +
                        "Turismo7 does not ship these files.\n\n" +
                        "Checks: each file must match a pinned SHA-256 hash and carry NVIDIA Corporation's digital " +
                        "signature, or it is not used.\n\n" +
                        "Needs an NVIDIA RTX card (frame generation: RTX 40 or newer). The files are NVIDIA's, under " +
                        "NVIDIA's licenses (see dlss\\" + DlssDownload.NoticeName + ").", "Download NVIDIA DLSS",
                        MessageBoxButtons.OKCancel) != DialogResult.OK) return;
                // Busy like Set up, so the state timer keeps Play, Set up and both DLSS buttons off
                // while the files in the dlss folder are replaced one by one.
                busy = true;
                RefreshState();
                status.Text = "Downloading the NVIDIA DLSS files...";
                var worker = new Thread(() =>
                {
                    string message;
                    try
                    {
                        int count = DlssDownload.Install(dlssDir, text => BeginInvoke((Action)(() => dlssStatus.Text = text)));
                        message = count == 0 ? "The NVIDIA DLSS files were already up to date."
                                             : "Downloaded and checked " + count + " NVIDIA DLSS file(s).";
                    }
                    catch (Exception e)
                    {
                        message = "Could not download the DLSS files: " + e.Message;
                    }
                    BeginInvoke((Action)(() =>
                    {
                        busy = false;
                        RefreshState();
                        refreshDlss();
                        MessageBox.Show(this, message);
                    }));
                }) { IsBackground = true };
                worker.Start();
            };
            // Race frame rate (GPU.race_fps_lock, the game gets it as SHADGT_FPS_LOCK): an even 30
            // by default; 60 when the PC keeps up. Busy race sections can stay under 60, and frames of
            // 16.7, 33 and 50 ms mixed judder more than an even 30. FEAT-GT7-317: above 60 the race
            // is worked out anew for every picture (SHADGT_RACE_RATE), and an accent line says what that
            // needs.
            var fpsRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var fpsLock = new DarkComboBox { Name = "RaceFrameRate", DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            fpsLock.Items.AddRange(RaceFrameRates.Select(rate => (object)(rate == 30 ? "30 fps (steady)" : rate + " fps")).ToArray());
            fpsRow.Controls.Add(new Label { Text = "Race frame rate", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
            fpsRow.Controls.Add(fpsLock);

            var fpsNote = noteLabel();
            fpsNote.ForeColor = Dark.AccentText;
            fpsNote.Text = "Above 60 fps is experimental and works in offline races. The race is then worked out anew for every " +
                           "picture, which needs a fast processor; with one that is too slow it goes on at 60. Menus, replays " +
                           "and online races stay at 60. The headset has a race rate of its own.";

            fpsLock.SelectedIndex = Array.IndexOf(RaceFrameRates, OfferedRaceFrameRate(ReadIntSetting("GPU", "race_fps_lock", 30)));
            fpsNote.Visible = RaceFrameRates[fpsLock.SelectedIndex] > 60;
            // Texture sharpness, shadows, reflections and spectators: the Picture card both games share.
            AddPictureSettings(graphicsPage, GameKind.GT7);
            BuildQuickGraphics(method,fg,fpsLock,fpsNote);
            if(PlusAA(k=>ReadIntSetting("GPU",k,0))!=0) {
                quality.Enabled=false;rcas.Enabled=false;
            }
            fpsRow.Dispose();
            // Shader cache size (GPU.driver_cache_gb, GPU.driver_cache_unlimited; the game gets it as
            // RYGT_DRIVER_CACHE_MAX_MB): the renderer's saved GPU shader cache, like NVIDIA's own
            // setting. 0 turns it off; a bigger cache keeps more cars and tracks compiled, and is saved
            // less often as it grows (each save copies it whole).
            // The driver keeps it in RAM, a little more than the file; a file over the limit is not loaded.
            var cacheRow = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            cacheRow.Controls.Add(new Label { Text = "Shader cache size (GB, 0 = off)", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) });
            var cacheSize = new NumericUpDown { Name="GraphicsShaderCache", Minimum = 0, Maximum = 100, DecimalPlaces = 0, Increment = 1, Width = 70,
                                                Value = Math.Max(0, Math.Min(100, ReadIntSetting("GPU", "driver_cache_gb", 2))) };
            var cacheUnlimited = new DarkCheckBox { Text = "Unlimited", AutoSize = true, Checked = ReadSetting("GPU", "driver_cache_unlimited", false), Margin = new Padding(10, 4, 0, 0) };
            cacheSize.Enabled = !cacheUnlimited.Checked;
            cacheRow.Controls.Add(cacheSize);
            cacheRow.Controls.Add(cacheUnlimited);
            graphicsCache.Controls.Add(cacheRow);
            cacheSize.ValueChanged += delegate
            {
                try { WriteSetting("GPU", "driver_cache_gb", (int)cacheSize.Value); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            cacheUnlimited.CheckedChanged += delegate
            {
                cacheSize.Enabled = !cacheUnlimited.Checked;
                try { WriteSetting("GPU", "driver_cache_unlimited", cacheUnlimited.Checked); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            // FIX-RT-037: the "AMD graphics fix" box (FIX-220, GPU.amd_graphics_fix, passed as
            // RYGT_AMD_SINGLE_SAMPLE_BARYCENTRIC) is gone. The renderer's own AMD fixes made it
            // unneeded, and with it on, shaders loaded slower and RX 6000 cards could crash loading
            // a race. A saved amd_graphics_fix=true is no longer read.
            // (FEAT-GTS-290: the shader pre-translation and compile pack boxes are on the Shaders page.)
            fpsLock.SelectedIndexChanged += delegate
            {
                fpsNote.Visible = RaceFrameRates[fpsLock.SelectedIndex] > 60;
                try { WriteSetting("GPU", "race_fps_lock", RaceFrameRates[fpsLock.SelectedIndex]); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };

            BuildVrDetail(graphicsPage); // FEAT-GT7-899

            // ---- Controls: the page both games share (BuildControlsPage, FEAT-RT-062).
            BuildControlsPage();

            // ---- Online: hosting, joining a friend (Online.cs)
            BuildOnlinePage();
            // ---- Account: the online account (Online.cs); nothing asks for one at start
            BuildAccountPage();
            BuildTrophiesPage();

            return refresh;
        }

        static readonly string[] FirmwareModulesGt7 = { "libSceFont", "libSceFontFt", "libSceFreeTypeOt", "libSceJson2", "libSceNgs2" };



        /// The largest dedicated video memory of the display adapters, in GB (0 when unknown):
        /// the drivers' HardwareInformation.qwMemorySize (64-bit, unlike WMI's AdapterRAM).
        internal static Func<List<VulkanDevice>> ProfileDevices = VulkanDevices.Enumerate;
        static VulkanDevice PreviewAdapter(string home)
        {
            try {
                string path=GameInfo.GT7.ConfigPath(home);
                var config=File.Exists(path)?new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string,object>>(
                    File.ReadAllText(path)):new Dictionary<string,object>();
                return ProfileAdapter(ProfileDevices(),PortableProfile.Get(config,"Vulkan.device_uuid") as string,
                    PortableProfile.Get(config,"Vulkan.gpu_id") as int? ?? -1);
            } catch(Exception) { return null; }
        }

        bool NativeWideActive()
        {
            if(target!=GameKind.GT7)return false;
            var settings=ReadGpuSettings(root,GameInfo.GT7);
            Func<string,object> read=k=>settings.ContainsKey(k)?settings[k]:null;
            var output=OutputSize(read);
            string mode=RenderResolution.SavedMode(false,read,output);
            return RenderResolution.PanelScene(false,RenderResolution.SavedShape(read,mode),output,mode,
                RenderResolution.SavedStretch(read,mode),name=>RendererReads(root,name));
        }

        Action refreshGt7Adapter;
        static bool CanUseGeneration(VulkanDevice gpu)
        {
            return CanUseDlss(gpu) && System.Text.RegularExpressions.Regex.IsMatch(gpu.Name,@"RTX\s*[4-9][0-9]{3}",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }
        internal static string DlssIssue(VulkanDevice gpu,bool generation,bool files,string lang)
        {
            Func<string,string,string,string> msg=(en,pt,es)=>lang==LauncherText.Portuguese?pt:lang==LauncherText.Spanish?es:en;
            if(gpu==null) return msg("Select an RTX in Display.","Selecione uma RTX na aba Tela.","Selecciona una RTX en Pantalla.");
            if(!(generation?CanUseGeneration(gpu):CanUseDlss(gpu)))
                return (gpu.Name??"GPU")+msg(" requires "," requer "," requiere ")+(generation?"RTX 40+":"NVIDIA RTX");
            if(!files) return msg("Download missing NVIDIA files.","Baixe os arquivos NVIDIA ausentes.","Descarga los archivos NVIDIA que faltan.");
            return msg("Ready","Pronto","Listo");
        }

        static bool CanUseDlss(VulkanDevice gpu)
        {
            return gpu!=null && gpu.VendorId==0x10de && (gpu.Name??"").IndexOf("RTX",StringComparison.OrdinalIgnoreCase)>=0;
        }

        static bool NeedsLightDefaults(VulkanDevice gpu,int threads)
        {
            return gpu==null || gpu.DeviceType!=2 || gpu.LocalBytes<6L*1024*1024*1024 || threads<8;
        }

        // In Follow mode native output must retain the original GT7 menu/track layout.
        internal static bool UseWideTemporal(int selection,string mode)
        {
            return selection>0 && !(selection==4 && mode=="native");
        }

        static string WideQuality(int choice,string saved,int fps,int tier)
        {
            if(choice==4)return saved;
            if(choice==2 || (choice==3 && (fps>0?fps<56:tier==1)))return "quality";
            return "native";
        }

        static int InstalledVramGb()
        {
            long best = 0;
            try
            {
                using (var cls = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls == null) return 0;
                    foreach (var name in cls.GetSubKeyNames())
                    {
                        try
                        {
                            using (var adapter = cls.OpenSubKey(name))
                            {
                                object size = adapter == null ? null : adapter.GetValue("HardwareInformation.qwMemorySize");
                                if (size is long) best = Math.Max(best, (long)size);
                            }
                        }
                        catch { } // Properties and other keys can't be opened
                    }
                }
            }
            catch { }
            return (int)Math.Round(best / (1024.0 * 1024 * 1024));
        }


        void AddGt7HdrLevels(TableLayoutPanel hdr, CheckBox hdrOutput)
        {
            // FIX-GT7-141: HDR output (GPU.hdr_allowed, the renderer's setting) and the display the
            // game is told of (GPU.hdr_display_peak_nits, which libSceSystemService reads when the
            // game starts: GT7 tone maps its scene to that peak). 1000 unless set, as the library
            // takes it; 0: the display as Windows describes it. The box goes from 0 to 300, the
            // lowest peak offered.
            // A value written by hand may be a decimal or "<peak>,<full frame>,<min>": its peak is
            // shown, and the file keeps it until the box is changed.
            int hdrPeakStored = 1000;
            {
                object stored = GpuSetting(root, "hdr_display_peak_nits");
                string text = stored == null || stored is bool ? null
                    : Convert.ToString(stored, System.Globalization.CultureInfo.InvariantCulture).Split(',')[0];
                double peak;
                if (text != null && double.TryParse(text, System.Globalization.NumberStyles.Float,
                                                    System.Globalization.CultureInfo.InvariantCulture, out peak) &&
                    !double.IsNaN(peak) && !double.IsInfinity(peak))
                {
                    // As the library reads it: 0 asks Windows, under 100 is no peak (1000).
                    hdrPeakStored = peak == 0 ? 0 : peak < 100 ? 1000 : (int)Math.Min(10000, Math.Round(peak));
                }
            }
            if (hdrPeakStored > 0 && hdrPeakStored < 300) hdrPeakStored = 300;
            var hdrPeak = new NumericUpDown { Minimum = 0, Maximum = 10000, DecimalPlaces = 0, Increment = 50, Width = 90,
                                              TextAlign = HorizontalAlignment.Right, Value = hdrPeakStored,
                                              Enabled = hdrOutput.Checked };
            hdr.Controls.Add(new SettingRow("Display peak brightness (nits, 0 = from Windows)", hdrPeak));
            hdr.Controls.Add(Hint("Turn on HDR in Windows first; these settings apply at the next game start. 1000 suits most HDR displays: " +
                                  "set your display's real peak if bright areas lose their detail or look dull. 0 takes the peak Windows reports for the display."));
            // The game's interface on an HDR output (GPU.hdr_paper_white_nits, the renderer's
            // FIX-GT7-143: it replaces the 250 nits GT7 gives its menus and HUD). 250 is the game's
            // own and writes nothing until the box is changed.
            var hdrWhite = new NumericUpDown { Minimum = 50, Maximum = 1000, DecimalPlaces = 0, Increment = 10, Width = 90,
                                               TextAlign = HorizontalAlignment.Right,
                                               Value = Math.Max(50, Math.Min(1000, ReadIntSetting("GPU", "hdr_paper_white_nits", 250))),
                                               Enabled = hdrOutput.Checked };
            hdr.Controls.Add(new SettingRow("Interface brightness (nits)", hdrWhite));
            hdr.Controls.Add(Hint("The white of the game's menus and race HUD on an HDR display. 250 is the game's own; lower it if they glare beside the scenery. Applies at the next game start."));
            hdrWhite.ValueChanged += delegate
            {
                try { WriteSetting("GPU", "hdr_paper_white_nits", (int)hdrWhite.Value); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            hdrOutput.CheckedChanged += delegate { hdrPeak.Enabled = hdrWhite.Enabled = hdrOutput.Checked; };
            // FEAT-RT-357. Keep the saved HDR values independent.
            var warning=Hint(GraphicsLabel("Interface brightness exceeds the display peak.","O brilho da interface ultrapassa o pico da tela.","El brillo de interfaz supera el pico de la pantalla."));
            hdr.Controls.Add(warning);
            Action checkHdr=delegate {warning.Visible=hdrOutput.Checked && hdrPeak.Value>0 && hdrWhite.Value>hdrPeak.Value;};
            hdrPeak.ValueChanged+=delegate {checkHdr();};
            hdrWhite.ValueChanged+=delegate {checkHdr();};
            hdrOutput.CheckedChanged+=delegate {checkHdr();};
            checkHdr();
            int hdrPeakShown = hdrPeakStored;
            hdrPeak.ValueChanged += delegate
            {
                int value = (int)hdrPeak.Value;
                if (value > 0 && value < 300)
                {
                    // One step down from 300 is 0 (Windows' data); anything else under 300, typed
                    // or stepped up from 0, is 300.
                    hdrPeak.Value = hdrPeakShown == 300 && value == 300 - (int)hdrPeak.Increment ? 0 : 300;
                    return;
                }
                if (value == hdrPeakShown) return;
                try
                {
                    WriteSetting("GPU", "hdr_display_peak_nits", value);
                    hdrPeakShown = value;
                }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
        }

        // Video memory (GPU.vram_budget_mb): how much of the graphics card's memory the renderer
        // plans for. Auto (0) uses the driver's budget, as before. A smaller value makes the
        // renderer free cached textures and render targets it hasn't used lately sooner, leaving
        // the rest of the card to other programs (or a card that shares memory).
        void AddVideoMemorySetting(TableLayoutPanel panel)
        {
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var label = new Label { Text = "Video memory (VRAM)", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
            var vram = new DarkComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, FlatStyle = FlatStyle.Flat };
            int card = InstalledVramGb();
            var sizes = new List<int> { 0 };
            foreach (int gb in new[] { 2, 3, 4, 6, 8, 10, 12, 16, 20, 24, 32, 48 })
            {
                if (card == 0 ? gb <= 24 : gb <= card) sizes.Add(gb);
            }
            foreach (int gb in sizes)
            {
                vram.Items.Add(gb == 0 ? (card > 0 ? "Auto (" + card + " GB card)" : "Auto")
                                       : gb + " GB" + (gb == card ? " (all)" : ""));
            }
            int stored = ReadIntSetting("GPU", "vram_budget_mb", 0);
            int index = 0;
            for (int i = 1; i < sizes.Count; ++i)
            {
                if (sizes[i] * 1024 <= stored) index = i; // the largest choice not above the stored value
            }
            vram.SelectedIndex = index;
            vram.SelectedIndexChanged += delegate
            {
                try { WriteSetting("GPU", "vram_budget_mb", sizes[vram.SelectedIndex] * 1024); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            row.Controls.Add(label);
            row.Controls.Add(vram);
            panel.Controls.Add(row);
        }


        // FEAT-RT-032 (RyGT #113): the game's language (General.system_language, the game gets it as
        // RYGT_SYSTEM_LANGUAGE). GT7 follows the console's system language, which the runtime reported
        // as English (US) unless RTY_SYSTEM_LANGUAGE was set by hand (RyGT PR #64). The ids are the
        // PS4's; a language the game doesn't have falls back to its own default.
        static readonly string[] SystemLanguages =
        {
            "Japanese", "English (US)", "French", "Spanish (Spain)", "German", "Italian", "Dutch",
            "Portuguese (Portugal)", "Russian", "Korean", "Chinese (Traditional)", "Chinese (Simplified)",
            "Finnish", "Swedish", "Danish", "Norwegian", "Polish", "Portuguese (Brazil)", "English (UK)",
            "Turkish", "Spanish (Latin America)", "Arabic", "French (Canada)", "Czech", "Hungarian",
            "Greek", "Romanian", "Thai", "Vietnamese", "Indonesian", "Ukrainian",
        };

        void AddLanguageSetting(TableLayoutPanel panel)
        {
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var label = new Label { Text = "Game language", AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
            var language = new DarkComboBox { Name="GameLanguageChoice", DropDownStyle = ComboBoxStyle.DropDownList, Width = 210, FlatStyle = FlatStyle.Flat };
            language.Items.AddRange(SystemLanguages);
            int stored;
            language.SelectedIndex = int.TryParse(Convert.ToString(GameSetting(root,"General","system_language")), out stored) &&
                                     stored >= 0 && stored < SystemLanguages.Length ? stored : 1;
            language.SelectedIndexChanged += delegate
            {
                try { WriteSetting("General", "system_language", language.SelectedIndex.ToString()); }
                catch (Exception e) { MessageBox.Show(this, "Could not save the setting: " + e.Message); }
            };
            row.Controls.Add(label);
            row.Controls.Add(language);
            panel.Controls.Add(row);
            var note=Hint("");
            Action showNote=delegate {
                var hint=Gt7Languages.Hint(language.SelectedIndex.ToString());
                note.Visible=hint!=null;
                note.Text=hint==null?"":state.Language=="pt-BR"?"GT7 EUA 1.73 · Selecione o idioma e refaça a configuração do jogo. Os textos precisam estar nos dados instalados.":
                    state.Language=="es-ES"?"GT7 EE. UU. 1.73 · Selecciona el idioma y vuelve a preparar el juego. Requiere los textos instalados.":hint;
            };
            language.SelectedIndexChanged+=delegate { showNote(); };
            panel.Controls.Add(note);
            showNote();
        }


        // FEAT-GT7-998: stable keys regardless of the launcher's display language.
        static readonly string[] WeightUnits = { "", "kg", "lbs" };

        // FEAT-GT7-275: use the same persistence and launch path as mass.
        internal static readonly string[] TorqueUnits = { "", "kgfm", "lbft", "nm" };
        internal static readonly string[] PowerUnits = { "", "ps", "hp", "kw" };

        // FEAT-RT-255: keep the same per-unit storage and startup mappings.
        void BuildUnitsPage()
        {
            var page=NewPage("Units","Units",LocalText(
                "Changes are saved automatically. Restart GT7 to use the new units.",
                "As alterações são salvas automaticamente. Reinicie o GT7 para usar as novas unidades."));
            pages["Units"].Padding=new Padding(46,22,46,16);
            var vehicle=Section(page,LocalText("Vehicle specifications","Especificações do veículo"));
            AddWeightUnitSetting(vehicle);
            vehicle.Controls.Add(Hint(LocalText(
                "Automatic follows the game language. The torque unit also changes the spring units.",
                "Automático segue o idioma do jogo. A unidade de torque também altera as unidades das molas.")));
            var speed=Section(page,LocalText("Speed","Velocidade"));
            string explanation=LocalText("The game language determines km/h or mph.",
                "O idioma do jogo define se a velocidade aparece em km/h ou mph.");
            var link=new Button {Name="GoToGameLanguage",Text=LocalText("Game language","Idioma do jogo"),
                AutoSize=true,Margin=new Padding(0,10,0,2)};
            link.Click+=delegate {
                ShowSettings("Display",false);
                var language=pages["Display"].Controls.Find("GameLanguageChoice",true).FirstOrDefault();
                if(language!=null){pages["Display"].ScrollControlIntoView(language);language.Focus();}
            };
            speed.Controls.Add(new SettingRow(explanation,link){NoLine=true});
        }

        void AddWeightUnitSetting(TableLayoutPanel panel)
        {
            AddUnit(panel, "WeightUnit", "Weight unit", "weight_unit", WeightUnits,
                Translate("Kilograms (kg)"), Translate("Pounds (lbs)"));
            AddUnit(panel, "TorqueUnit", Translate("Torque unit"), "torque_unit", TorqueUnits, "kgf·m", "lb·ft", "N·m");
            AddUnit(panel, "PowerUnit", Translate("Power unit"), "power_unit", PowerUnits, "cv / PS", "hp", "kW");

        }

        void AddUnit(TableLayoutPanel panel, string name, string caption, string key, string[] values, params string[] labels)
        {
            var row = new FlowLayoutPanel { AutoSize = true, BackColor = Color.Transparent, Margin = new Padding(0, 4, 0, 2), WrapContents = false };
            var label = new Label { Text = caption, AutoSize = false, Width = 196, Height = 20, BackColor = Color.Transparent, Margin = new Padding(0, 6, 8, 0) };
            var unit = new DarkComboBox { Name = name, AccessibleName=Translate(caption), DropDownStyle = ComboBoxStyle.DropDownList, Width = 260, FlatStyle = FlatStyle.Flat };
            unit.Items.Add(Translate("Automatic (game language)"));
            unit.Items.AddRange(labels);
            int saved = Math.Max(0, Array.IndexOf(values, ReadStringSetting("General", key, "")));
            unit.SelectedIndex = saved;
            unit.SelectedIndexChanged += delegate
            {
                int index = unit.SelectedIndex;
                if (index < 0 || index == saved) return;
                try
                {
                    WriteSetting("General", key, values[index]);
                    saved = index;
                }
                catch (Exception e)
                {
                    unit.SelectedIndex = saved;
                    MessageBox.Show(this, Translate("Could not save the unit.") + " " + e.Message);
                }
            };
            row.Controls.Add(label);
            row.Controls.Add(unit);
            panel.Controls.Add(row);
        }

        // FIX-GT7-277. Keep the runtime key and supply the renderer key before
        // explicit advanced overrides. Never pass unvalidated JSON to samplers.
        internal static void ConfigureTextureDetail(ProcessStartInfo start,string root)
        {
            string bias=GpuSetting(root,"texture_lod_bias") as string;
            if(!PortableProfile.Accepted("GPU.texture_lod_bias",bias)) bias="0";
            start.EnvironmentVariables["RYGT_TEXTURE_LOD_BIAS"]=bias;
            start.EnvironmentVariables["SHADGT_TEXTURE_LOD_BIAS"]=bias;
        }

        internal static void ConfigureWeightUnit(ProcessStartInfo start, string root)
        {
            SetUnit(start, root, "weight_unit", WeightUnits);
            SetUnit(start, root, "torque_unit", TorqueUnits);
            SetUnit(start, root, "power_unit", PowerUnits);
        }

        static void SetUnit(ProcessStartInfo start, string root, string setting, string[] values)
        {
            string key = "SHADGT_GT7_" + setting.ToUpperInvariant();
            string value = GameSetting(root, "General", setting) as string;
            if (Array.IndexOf(values, value) > 0) start.EnvironmentVariables[key] = value;
            else start.EnvironmentVariables.Remove(key);
        }

        /// A GPU section setting from the game's settings file, or null.
        // FEAT-RT-349: one scene policy for the launcher, settings preview and report.
        static readonly string[] PlusNames={"Original","Performance","Balanced","Fidelity","Ultra","Custom"};
        static string PlusName(int id) {return PlusNames[id>=0 && id<PlusNames.Length?id:0];}
        internal static bool FixedPlus(int id) {return id>=1 && id<=4;}
        internal static bool HeadsetLaunch(ProcessStartInfo start,List<EnvVar> overrides) {
            var probe=new ProcessStartInfo();
            probe.EnvironmentVariables["SHADGT_VR"]=start.EnvironmentVariables["SHADGT_VR"]??"";
            CustomEnvironment.Apply(probe,overrides);
            return (probe.EnvironmentVariables["SHADGT_VR"]??"").StartsWith("1");
        }
        internal static Func<string,object> GraphicsScene(Func<string,object> saved,bool headset=false) {
            if(headset)return saved;
            int p=PlusMode(saved,"t7plus_profile",5);
            if(p==0)return saved;
            var scene=new Dictionary<string,object>();
            string bias=PlusTextureBias(saved);
            if(bias!=null)scene["texture_lod_bias"]=bias;
            if(FixedPlus(p)) {
                // Leave the user's PS4 mode and panel shape alone. Larger cubes need a Pro TV layout.
                bool pro=LargeCarReflections(saved);
                scene["shadow_map_size"]=new[]{"","1024","2048","2048","4096"}[p];
                scene["shadow_range"]=p==1?"0.5":p==2?"1":"2";
                scene["wet_reflections"]=true;
                scene["wet_mirror_smooth"]=new[]{"","0.5","4","8","16"}[p];
                scene["cube_pixels"]=p==1?"128":pro && p>=3?"512":"256";
                scene["no_spectators"]=p==1;
                scene["t7_profile"]=p;
                scene["t7_af"]=p==1 || p==2?3:4;
            } else {
                scene["t7_profile"]=5;
                int af=PlusMode(saved,"t7plus_af",4);
                if(af>0)scene["t7_af"]=af;
            }
            return k=>scene.ContainsKey(k)?scene[k]:saved(k);
        }
        internal static readonly string[] PreviewKeys={"shadow_map_size","shadow_range","wet_mirror_smooth","wet_reflections","cube_pixels","texture_lod_bias","ps4_pro_blur","ps4_pro_replays60","ps4_pro_replay_blur","ps4_pro_garage60","ps4_pro_lod"};
        internal static Dictionary<string,object> PreviewValues(int profile,Func<string,object> get,string home=null)
        {
            var values=new Dictionary<string,object>{{"GPU.t7_profile",profile}};
            if(profile==5) {
                int old=get("t7_profile") as int? ?? 0;
                if(old>0 && old<=7 && old!=5 && Equals(get("t7_af"),0))
                    values["GPU.t7_af"]=old==1?2:old==2?3:4;
                return values;
            }
            values["GPU.t7_af"]=0;
            values["GPU.t7_detail"]=profile>=6;
            if(profile==0) {
                if(home==null)return values;
                var device=PreviewAdapter(home);
                var size=OutputSize(get);
                int recommended=PreviewTier(device==null?0:(int)(device.LocalBytes>>30),Environment.ProcessorCount,
                    (long)size.Width*size.Height,PreviousRaceFps(home));
                var plan=PreviewValues(recommended,get);
                plan["GPU.t7_profile"]=0;
                return plan;
            }
            int tier=profile>=6?4:profile;
            bool wide=RenderResolution.UseNativeGt7Ultrawide(false,get("screen_aspect") as string ?? "auto",OutputSize(get));
            string mode=get("ps4_pro_mode") as string;
            bool pro=mode=="1080p" || UsesCheckerboard(mode,Equals(get("ps4_pro_checkerboard"),true));
            if(mode=="full" && tier<3) {
                values["GPU.ps4_pro_mode"]="custom";
                values["GPU.ps4_pro_checkerboard"]=true;
            }
            object[] data={new[]{"","1024","2048","2048","4096"}[tier],
                tier>=3?"2":"1",new[]{"","1","4","8","16"}[tier],true,
                tier>=3 && !wide && pro?(profile==7?"1024":"512"):"256",profile==7?"-0.5":tier<=2?"-0.5":"-1",
                tier>=3,true,tier>=3,true,tier>=2};
            for(int i=0;i<data.Length;i++) values["GPU."+PreviewKeys[i]]=data[i];
            return values;
        }

        static void SyncPreviewEdit(Dictionary<string,object> config,string key,object value,string home=null)
        {
            Func<string,object> get=k=>PortableProfile.Get(config,"GPU."+k);
            if(key=="t7_profile") {
                PortableProfile.Merge(config,PreviewValues((int)value,get,home));
                return;
            }
            int p=get("t7_profile") is int?(int)get("t7_profile"):0;
            if(p<0 || p>7 || p==5) return;
            if(p==0){if(PreviewKeys.Contains(key))PortableProfile.Merge(config,new Dictionary<string,object>{{"GPU.t7_profile",5}});return;}
            if(!PreviewKeys.Contains(key) && key!="t7_detail" && key!="t7_af" && key!="ps4_pro_mode" && key!="screen_aspect")return;
            // Keep the rest of the active preset when an individual option changes.
            var changes=new Dictionary<string,object>{{"GPU.t7_profile",5}};
            if(key!="t7_af" && (get("t7_af")==null || Equals(get("t7_af"),0))) changes["GPU.t7_af"]=p==1?2:p==2?3:4;
            if(key=="screen_aspect" || key=="ps4_pro_mode") {
                changes["GPU.cube_pixels"]=PreviewValues(p,get)["GPU.cube_pixels"];
                if(key=="screen_aspect") { changes["GPU.t7_profile"]=p; changes.Remove("GPU.t7_af"); }
            }
            PortableProfile.Merge(config,changes);
        }

        Action refreshPreviewOptions;
        bool syncingPreview;
        // FEAT-RT-356. Only read packaged binaries. Never follow links to other storage.
        internal static string[] CheckBinaries(string home)
        {
            var bad = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using(var hash=System.Security.Cryptography.SHA256.Create())
            foreach(string line in File.ReadLines(Path.Combine(home,"SHA256SUMS.txt"))) {
                if(line.Length<67 || line.Substring(64,2)!="  ") continue;
                string name=line.Substring(66).Replace('\\','/');
                if(!new[]{".exe",".dll",".prx"}.Contains(Path.GetExtension(name),StringComparer.OrdinalIgnoreCase)) continue;
                string file=home;
                try {
                    foreach(var part in name.Split('/')){
                        if(part.Length==0 || part=="." || part==".." || part.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                            throw new InvalidDataException();
                        file=Path.Combine(file,part);
                        if((File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0) throw new InvalidDataException();
                    }
                    using(var stream=File.OpenRead(file))
                        if(!String.Equals(BitConverter.ToString(hash.ComputeHash(stream)).Replace("-",""),line.Substring(0,64),StringComparison.OrdinalIgnoreCase))
                            bad.Add(name);
                } catch(IOException){bad.Add(name);}
                  catch(UnauthorizedAccessException){bad.Add(name);}
                  catch(InvalidDataException){bad.Add(name);}
                seen.Add(name);
            }
            foreach(string key in new[]{"Turismo7.exe","libs/libSceVideoOut.prx"}) if(!seen.Contains(key))bad.Add(key);
            return bad.ToArray();
        }

        internal static void MonitorOptions(ProcessStartInfo start,int mirror,int spray) {
            var e=start.EnvironmentVariables;
            if((e["SHADGT_VR"]??"").StartsWith("1"))return;
            if((mirror==1 || mirror==2) && !e.ContainsKey("T7_MONITOR_MIRROR"))e["T7_MONITOR_MIRROR"]=mirror==1?"1.5":"2";
            if(spray>=1 && spray<=3 && !e.ContainsKey("T7_MONITOR_SPRAY"))e["T7_MONITOR_SPRAY"]=spray.ToString();
        }
        // FEAT-RT-363. One logical mode, compatible with both switches saved by 3.1.4.
        internal enum VulkanMode { Standard, Compatibility, Maximum }
        ComboBox compatibilityMode;
        internal static VulkanMode ResolveVulkanMode(bool singleQueue,bool maximum) {
            return maximum ? VulkanMode.Maximum : singleQueue ? VulkanMode.Compatibility : VulkanMode.Standard;
        }
        VulkanMode CurrentVulkanMode() {
            return ResolveVulkanMode(ReadIntSetting("GPU","t7_single_queue",0)==1,ReadSetting("GPU","t7_compatibility",false));
        }
        internal static void ApplySubmission(ProcessStartInfo start,int mode,bool standard) {
            var e=start.EnvironmentVariables;
            if(!standard || (e["SHADGT_VR"]??"").StartsWith("1") || e.ContainsKey("SHADGT_FEED_GPU_MIN") || e["SHADGT_FEED_GPU"]=="0")return;
            if(mode==1 || mode==2)e["SHADGT_FEED_GPU_MIN"]=mode==1?"64":"256";
        }
        internal static void ApplyCompatibility(ProcessStartInfo start,int mirrors,int particles,bool safe)
        {
            var e=start.EnvironmentVariables;
            if(mirrors>=1 && mirrors<=3 && e["SHADGT_VR"]=="1" && !e.ContainsKey("SHADGT_VR_MIRROR_SCALE"))
                e["SHADGT_VR_MIRROR_SCALE"]=new[]{"","1","1.5","2"}[mirrors];
            if((particles==1 || particles==2) && !e.ContainsKey("SHADGT_VR_PARTICLE_QUEUE"))
                e["SHADGT_VR_PARTICLE_QUEUE"]=particles==1?"0":"4";
            if(!safe)return;
            e["SHADGT_RECORDERS"]="1";
            e["SHADGT_PARALLEL_RECORDING"]="0";
            e["SHADGT_ASYNC_COMPUTE"]="0";
            e["SHADGT_VR_CULL_QUEUE"]="0";
            e["SHADGT_VR_PARTICLE_QUEUE"]="0";
        }

        internal static int PreloadWidth(int gb,int threads) {
            // Bound background work only. Unknown GPU memory is not a high-end device.
            return Math.Max(1,Math.Min(gb<6?2:gb<10?4:8,threads/2));
        }
        static string FrameTail(List<int> sorted,System.Globalization.CultureInfo culture) {
            int n=sorted.Count;
            return string.Format(culture,"P50 {0:F2} ms   P95 {1:F2} ms   0.1% Low {2:F2}   >100 ms × {3}",
                sorted[(n-1)/2]/1000.0,sorted[(int)Math.Ceiling(n*0.95)-1]/1000.0,
                1e6/sorted.Skip(n-1-(n-1)/1000).Average(),sorted.Count(v=>v>100000));
        }
        // FEAT-RT-353: recommendations never overwrite a saved choice.
        // FEAT-RT-366: only completed monitor races on this GPU at this output size.
        static string RaceDevice(VulkanDevice adapter,Size output) {
            if(adapter==null || string.IsNullOrWhiteSpace(adapter.Uuid))return "";
            return adapter.Uuid+" "+output.Width+"x"+output.Height;
        }
        internal static int CalibratedFps(string home,string device) {
            if(string.IsNullOrEmpty(device))return 0;
            try {
                var values=new List<int>();
                var folder=Path.Combine(home,"launcher","Benchmark");
                foreach(string path in Directory.GetFiles(folder,"*.txt").OrderByDescending(x=>x).Take(12)){
                    if(new FileInfo(path).Length>65536)continue;
                    string line=File.ReadLines(path).FirstOrDefault(x=>x.StartsWith("T7-RACE "+device+" ",StringComparison.Ordinal));
                    int value;
                    if(line!=null && int.TryParse(line.Substring(device.Length+9),out value) && value>0 && value<=1000)values.Add(value);
                    if(values.Count==3)break;
                }
                if(values.Count>=2){values.Sort();return values.Count==3?values[1]:(values[0]+values[1])/2;}
            }catch(IOException){}catch(UnauthorizedAccessException){}
            return 0;
        }
        internal static int SuggestedProfile(VulkanDevice gpu) {
            if(gpu==null)return 2;
            if(gpu.DeviceType==1)return 1;
            if(gpu.LocalBytes<=0)return 2;
            if(gpu.LocalBytes<(6L<<30))return 1;
            return gpu.DeviceType==2 && gpu.LocalBytes>=(12L<<30)?3:2;
        }

        internal static void GameLocale(ProcessStartInfo start,object value) {
            int id;
            string raw=Convert.ToString(value,System.Globalization.CultureInfo.InvariantCulture);
            if(raw=="zh-Hans")raw="11";
            if(raw=="zh-Hant")raw="10";
            if(!int.TryParse(raw,out id)||id<0||id>30)return;
            start.EnvironmentVariables["RYGT_SYSTEM_LANGUAGE"]=id.ToString(System.Globalization.CultureInfo.InvariantCulture);
            if(id==10 || id==11) {
                string tag=id==11?"zh-Hans":"zh-Hant";
                start.EnvironmentVariables["SHADGT_SYSTEM_LANGUAGE"]=tag;
                start.EnvironmentVariables["SHARED_SYSTEM_LANGUAGE"]=tag;
            }
        }

        // FEAT-RT-365: structured export also accepts reports from earlier releases.
        internal static string BenchmarkExport(int format,string display,string[] files) {
            if(format==2)return "<!doctype html><meta charset=\"utf-8\"><title>Turismo7 | Benchmark</title>"+
                "<style>body{background:#10141c;color:white;margin:4%;font:16px system-ui}h1{border-bottom:3px solid #168aff}pre{white-space:pre-wrap;overflow-wrap:anywhere}</style>"+
                "<h1>Turismo7 · Benchmark</h1><pre>"+System.Net.WebUtility.HtmlEncode(display)+"</pre>";
            if(format!=3)return display;
            var csv=new StringBuilder("session,version,fps_avg,fps_min,fps_low_1pct,p99_ms,ram_peak_mib,vram_peak_mib,over_50ms,over_250ms\r\n");
            foreach(string file in files) {
                var lines=File.ReadAllLines(file);
                var stats=lines.FirstOrDefault(x=>x.StartsWith("T7-STATS "));
                if(stats==null)continue;
                var values=stats.Substring(9).Split(' ');
                if(values.Length!=4 || values.Any(v=>!System.Text.RegularExpressions.Regex.IsMatch(v,@"^[0-9]+(?:\.[0-9]+)?$")))continue;
                var extra=lines.FirstOrDefault(x=>System.Text.RegularExpressions.Regex.IsMatch(x,@"^T7-RUN [0-9][a-zA-Z0-9.-]*( [0-9]+){4}$"));
                var fields=extra==null?new[]{"","","","",""}:extra.Substring(7).Split(' ');
                string name=Path.GetFileNameWithoutExtension(file);
                csv.Append("T7-"+System.Text.RegularExpressions.Regex.Replace(name,@"[^\w.-]","_")+","+fields[0]+","+string.Join(",",values)+","+string.Join(",",fields.Skip(1))+"\r\n");
            }
            return csv.ToString();
        }

        internal static string CompareRuns(string[] files) {
            var rows=new List<double[]>();
            foreach(var f in files.Take(2)) {
                var line=File.ReadLines(f).FirstOrDefault(x=>x.StartsWith("T7-STATS "));
                if(line==null)return "";
                var parts=line.Substring(9).Split(' ');
                if(parts.Length!=4)return "";
                var v=new double[4];
                for(int i=0;i<4;i++)if(!double.TryParse(parts[i],System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,out v[i])||double.IsNaN(v[i])||double.IsInfinity(v[i]))return "";
                rows.Add(v);
            }
            if(rows.Count!=2)return "";
            var d=rows[0].Zip(rows[1],(a,b)=>(a-b).ToString("+0.00;-0.00;0.00")).ToArray();
            return "Δ A − B    FPS Ø "+d[0]+"    min "+d[1]+"    1% Low "+d[2]+"    P99 "+d[3]+" ms\n\n";
        }

        internal static void WriteBenchmark(string file,long ram,int code,string options,string language="en-US",string device="") {
            string locale=LauncherText.Normalize(language);
            var culture=System.Globalization.CultureInfo.GetCultureInfo(locale);
            Func<string,string,string,string> word=(en,pt,es)=>locale=="pt-BR"?pt:locale=="es-ES"?es:en;
            string unit=word("frames","quadros","fotogramas");
            if(!File.Exists(file)) return;
            var frames=new List<int>();
            var replay=new List<int>(); // FEAT-RT-366
            var race=new List<int>(); int vram=0, previous=0, uncertain=0;
            int translate=0,compile=0;
            long cpuSum=0,gpuSum=0;
            int cpuN=0,gpuN=0,maxTemp=0,peakBudget=0;
            double pressure=0;
            foreach(string row in File.ReadLines(file)){
                var c=row.Split(',');
                if(c.Length==7 && c[0]=="H") {
                    int cpu,gpu,working,temp,used,budget;
                    if(!int.TryParse(c[1],out cpu) || !int.TryParse(c[2],out gpu) || !int.TryParse(c[3],out working) ||
                       !int.TryParse(c[4],out temp) || !int.TryParse(c[5],out used) || !int.TryParse(c[6],out budget))continue;
                    if(cpu>=0 && cpu<=100){cpuSum+=cpu;cpuN++;}
                    if(gpu>=0 && gpu<=100){gpuSum+=gpu;gpuN++;}
                    if(temp>0 && temp<150)maxTemp=Math.Max(maxTemp,temp);
                    if(working>0)ram=Math.Max(ram,((long)working)<<20);
                    if(budget>0 && used>=0 && (double)used/budget>pressure) {
                        pressure=(double)used/budget;
                        peakBudget=budget;
                    }
                    continue;
                }
                int us,t,p;
                if((c.Length!=3 && c.Length!=5) || !int.TryParse(c[0],out us) || us<=0 || !int.TryParse(c[1],out t) || !int.TryParse(c[2],out p) || t<0 || p<0) {previous=0;continue;}
                int mb=0;
                if(c.Length==5 && ((c[3]!="0" && c[3]!="1" && c[3]!="2" && c[3]!="3") ||
                    !int.TryParse(c[4],out mb) || mb<0)){previous=0;continue;}
                if(c.Length==3) previous=0;
                translate=Math.Max(translate,t); compile=Math.Max(compile,p);
                if(c.Length==5){
                    vram=Math.Max(vram,mb);
                    // The tour heuristic also fires in player events. Preserve the
                    // running signal, tag ambiguous samples and omit transitions.
                    int state=c[3][0]-'0';
                    if(state!=0 && previous==state){
                        if(state==3)replay.Add(us);else race.Add(us);
                        if(state==2)uncertain++;
                    }
                    previous=state;
                }
                frames.Add(us);
            }
            if(frames.Count==0)return;
            string track="GT7 · —";
            if(race.Count>0){
                race.Sort();
                track=string.Format(culture,"GT7 🏁   FPS Ø {0:F2}   min {1:F2}   1% Low {2:F2}   Ø {3:F2} ms   >50 ms × {4}",1e6/race.Average(),1e6/race.Last(),1e6/race.Skip(race.Count-(race.Count+99)/100).Average(),race.Average()/1000,race.Count(v=>v>50000));
                track+=string.Format(culture,"   P99 {0:F2} ms   >250 ms × {1}",race[(int)Math.Ceiling(race.Count*0.99)-1]/1000.0,race.Count(v=>v>250000));
                track+="\n"+FrameTail(race,culture);
                if(uncertain>0)track+="\n* "+uncertain+" "+unit+" · "+word("GT7 / Demo?","GT7 / Demonstração?","GT7 / ¿Demostración?");
            }
            if(replay.Count>0){
                replay.Sort();
                track+="\n"+word("Loaded replay","Replay carregado","Repetición cargada")+
                    string.Format(culture," · {0} {1} · FPS Ø {2:F2} · P99 {3:F2} ms",replay.Count,unit,1e6/replay.Average(),replay[(int)Math.Ceiling(replay.Count*.99)-1]/1000.0);
            }
            var graph=new StringBuilder();
            int step=(frames.Count+59)/60;
            for(int i=0;i<frames.Count;i+=step){
                int peak=0;
                for(int j=i;j<Math.Min(frames.Count,i+step);j++) peak=Math.Max(peak,frames[j]);
                graph.Append("▁▂▃▄▅▆▇█"[Math.Min(7,peak/10000)]);
            }
            frames.Sort();
            int count=frames.Count, low=(count+99)/100;
            var lines=new[]{
                LauncherVersion.Banner+"   ·   "+Path.GetFileNameWithoutExtension(file)+"   ·   "+count+" "+unit+" · "+word("Guest FPS (no generated frames)","FPS do jogo (sem quadros gerados)","FPS del juego (sin fotogramas generados)"),
                string.Format(culture,"FPS Ø {0:F2}     min {1:F2}     1% Low {2:F2}",1e6/frames.Average(),1e6/frames.Last(),1e6/frames.Skip(count-low).Average()),
                string.Format(culture,"Ø {0:F2} ms     >50 ms × {1}     >250 ms × {2}",frames.Average()/1000,frames.Count(v=>v>50000),frames.Count(v=>v>250000)),
                FrameTail(frames,culture)+string.Format(culture,"   P99 {0:F2} ms",frames[(int)Math.Ceiling(count*0.99)-1]/1000.0),
                string.Format(culture,"FPS max {0:F2}",1e6/frames.First()),
                graph.ToString(),track,
                "CPU Ø "+(cpuN==0?"—":cpuSum/cpuN+"%")+"     GPU Ø "+(gpuN==0?"—":gpuSum/gpuN+"%")+
                    (maxTemp>0?"     GPU max "+maxTemp+" °C":""),
                peakBudget>0?word("Peak budget use","Pico de uso do orçamento Vulkan","Uso máximo del presupuesto Vulkan")+" "+pressure.ToString("P0",culture)+" / "+peakBudget+" MiB":"",
                pressure>=.90?word("High memory pressure. Try smaller reflections or shadows.","Memória sob pressão. Reduza os reflexos dos carros ou as sombras.","Presión de memoria alta. Reduce los reflejos de coches o las sombras."):
                gpuN>=10 && gpuSum>=95L*gpuN?word("High GPU load. Try a lower render resolution.","Uso elevado da GPU. Teste uma resolução de renderização menor.","Alta carga de GPU. Prueba una resolución menor."):"",
                "VRAM (Vulkan) "+(vram>0?vram+" MiB":"—"),
                "RAM "+(ram>0?(ram>>20)+" MiB":"—")+"     "+word("Exit","Saída","Salida")+" "+code,
                word("Pretranslate","Pré-tradução","Traducción previa")+" ≥ "+translate+"     "+word("Precompile","Pré-compilação","Precompilación")+" ≥ "+compile, options,
                "T7-RUN "+LauncherVersion.Semantic+" "+Math.Max(0,ram>>20)+" "+vram+" "+frames.Count(v=>v>50000)+" "+frames.Count(v=>v>250000),
                string.Format(System.Globalization.CultureInfo.InvariantCulture,"T7-STATS {0:F4} {1:F4} {2:F4} {3:F4}",
                    1e6/frames.Average(),1e6/frames.Last(),1e6/frames.Skip(count-low).Average(),frames[(int)Math.Ceiling(count*0.99)-1]/1000.0)};
            if(code==0 && race.Count>=600 && uncertain==0 && !string.IsNullOrEmpty(device))
                lines=lines.Concat(new[]{"T7-RACE "+device+" "+(int)Math.Round(1e6/race.Average())}).ToArray();
            File.WriteAllLines(Path.ChangeExtension(file,"txt"),lines,Encoding.UTF8);
            foreach(var old in Directory.GetFiles(Path.GetDirectoryName(file),"????????-??????-???.csv").OrderByDescending(x=>x).Skip(10))
                if(System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(old),@"^\d{8}-\d{6}-\d{3}\.csv$") && File.Exists(Path.ChangeExtension(old,"txt")))File.Delete(old);
        }

        void ShowBenchmark(){
            string path=Path.Combine(root,"launcher","Benchmark");
            Directory.CreateDirectory(path);
            using(var dialog=new Form{Text="Turismo7   /   Benchmark",StartPosition=FormStartPosition.CenterParent,Size=new Size(830,640),BackColor=Dark.Field}){
                var log=new RichTextBox{Dock=DockStyle.Fill,ReadOnly=true,BackColor=Dark.Field,ForeColor=Color.White,BorderStyle=BorderStyle.None,Font=new Font("Consolas",10),DetectUrls=false};
                dialog.Controls.Add(log);
                var files=Directory.GetFiles(path,"*.txt").OrderByDescending(x=>x).ToArray();
                var bar=new FlowLayoutPanel{Dock=DockStyle.Top,AutoSize=true,Padding=new Padding(6),WrapContents=true};
                var a=new DarkComboBox{Width=196,DropDownStyle=ComboBoxStyle.DropDownList};
                var b=new DarkComboBox{Width=196,DropDownStyle=ComboBoxStyle.DropDownList};
                foreach(var file in files) {
                    a.Items.Add("A · "+Path.GetFileNameWithoutExtension(file));
                    b.Items.Add("B · "+Path.GetFileNameWithoutExtension(file));
                }
                b.Items.Add(GraphicsLabel("No comparison","Sem comparação","Sin comparación"));
                if(files.Length>0)a.SelectedIndex=0;
                b.SelectedIndex=files.Length>1?1:files.Length;
                string[] picked=new string[0];
                Action render=delegate {
                    picked=new[]{a.SelectedIndex,b.SelectedIndex}.Where(n=>n>=0 && n<files.Length).Distinct().Select(n=>files[n]).ToArray();
                    if(picked.Length==0){log.Text=GraphicsLabel("No sessions yet.","Nenhuma sessão gravada.","Todavía no hay sesiones.");return;}
                    log.Text=GraphicsLabel("Sessions include menus and loading. * may include demo","Sessões incluem menus e carregamentos. * pode incluir demonstração","Las sesiones incluyen menús y cargas. * puede incluir demostración")+
                        "\n10 ms / ▂    70+ ms / █\n\n"+CompareRuns(picked)+string.Join("\n\n",picked.Select((f,i)=>(i==0?"A · ":"B · ")+string.Join("\n",File.ReadLines(f).Where(x=>!x.StartsWith("T7-STATS ") && !x.StartsWith("T7-RUN ") && !x.StartsWith("T7-RACE ")))));
                };
                a.SelectedIndexChanged+=delegate {render();};b.SelectedIndexChanged+=delegate {render();};
                var export=new Button{Text=GraphicsLabel("Export","Exportar","Exportar"),FlatStyle=FlatStyle.Flat,AutoSize=true,ForeColor=Dark.Text,Enabled=files.Length>0};
                export.Click+=delegate {
                    using(var save=new SaveFileDialog{FileName="Turismo7-Benchmark",Filter="TXT|*.txt|HTML|*.html|CSV|*.csv",RestoreDirectory=true})
                        if(save.ShowDialog(dialog)==DialogResult.OK)try {File.WriteAllText(save.FileName,BenchmarkExport(save.FilterIndex,log.Text,picked),Encoding.UTF8);}
                        catch(Exception ex){MessageBox.Show(dialog,ex.Message);}
                };
                bar.Controls.AddRange(new Control[]{a,b,export});
                dialog.Controls.Add(bar);
                render();
                dialog.ShowDialog(this);
            }
        }

        // FEAT-RT-341. Restore only values owned by this optional layer.
        internal static int PlusMode(Func<string,object> get,string key,int max) {
            var value=get(key);
            return value is int && (int)value>=0 && (int)value<=max ? (int)value : 0;
        }
        internal static int PlusAA(Func<string,object> get) {
            int p=PlusMode(get,"t7plus_profile",5);
            // FIX-RT-346: Fidelity+ uses spatial MLAA at every aspect ratio.
            return p==5 ? PlusMode(get,"t7plus_aa",7) : new[]{0,1,2,2,5}[p];
        }
        // FIX-RT-343. Use the exact panel shape for native AA, even on older stretched profiles.
        internal static bool NativeWideAA(Func<string,object> get, Size output) {
            int profile=PlusMode(get,"t7plus_profile",5);
            return (profile==2 || profile==3 || PlusAA(get)==3) && RenderResolution.SupportsWideScene(output);
        }
        internal static void PlusSync(Dictionary<string,object> gpu) {
            Func<string,object> get=k=>gpu.ContainsKey(k)?gpu[k]:null;
            int aa=PlusAA(get);
            foreach(string k in new[]{"dlss_enabled","fsr_enabled","fsr3_enabled","upscale_quality","rcas_enabled","t7_wide"}) {
                string old="t7previous_"+k;
                if(aa==0) {
                    if(gpu.ContainsKey(old)) {
                        if(gpu[old]==null)gpu.Remove(k); else gpu[k]=gpu[old];
                        gpu.Remove(old);
                    }
                    continue;
                }
                if(!gpu.ContainsKey(old))gpu[old]=get(k);
                if(k=="upscale_quality")gpu[k]="native";
                else if(k=="t7_wide")gpu[k]=aa==3?1:0;
                else gpu[k]=k=="dlss_enabled"?aa==4:(k=="fsr_enabled" || k=="fsr3_enabled") && aa==3;
            }
        }
        internal static Size SuperSize(Size output,int aa) {
            if(aa<5||aa>7)return output;
            int percent=new[]{125,150,200}[aa-5];
            int h=(int)Math.Round(output.Height*percent/100.0);
            int w=(int)Math.Round(output.Width*percent/1600.0)*16;
            if((long)output.Width*9==(long)output.Height*16)h=w/16*9;
            var s=new Size(w,h);
            if(h<=output.Height || w<=output.Width || !RenderResolution.NativeSize(RenderResolution.ModeKey(s),output).HasValue)
                throw new InvalidOperationException("SSAA "+percent+"% ("+w+" × "+h+") — unsupported resolution. Max 2160p / 8.29 MP.");
            return s;
        }
        // FEAT-RT-348: the base setting and the launch must agree about texture overrides.
        // The saved manual bias stays independent of each fixed preset.
        internal static string PlusTextureBias(Func<string,object> get) {
            int p=PlusMode(get,"t7plus_profile",5);
            int level=p==0?0:p==5?PlusMode(get,"t7plus_texture",3):p==1?1:p==3?3:2;
            if(FixedPlus(p)) {
                int custom=PlusMode(get,"t7plus_lod_"+p,3);
                if(custom!=0)level=custom;
            }
            return new string[]{null,"0","-0.5","-1"}[level];
        }
        internal static void ApplyPlus(ProcessStartInfo start,Func<string,object> get) {
            var e=start.EnvironmentVariables;
            int p=PlusMode(get,"t7plus_profile",5),aa=PlusAA(get);
            e.Remove("TURISMO7_FILTER");
            if(p==0)return;
            e["TURISMO7_AA_MODE"]=new[]{"Original","FXAA","MLAA","FSR Native AA","DLAA","SSAA 125%","SSAA 150%","SSAA 200%"}[aa];
            // FEAT-RT-347: both MLAA presets share the native layout, with distinct sampling and sharpening.
            int af=p==5?PlusMode(get,"t7plus_af",4):p<=2?3:4;
            int sharp=p==5?PlusMode(get,"t7plus_sharp",3):p==2?1:p==3?2:0;
            string bias=PlusTextureBias(get);
            if(af>0)e["SHADGT_ANISOTROPY"]=new[]{"","0","4","8","16"}[af];
            if(bias!=null)e["SHADGT_TEXTURE_LOD_BIAS"]=e["RYGT_TEXTURE_LOD_BIAS"]=bias;
            if(aa==0 && sharp==0)return;
            if(Equals(get("hdr_allowed"),true)||Equals(get("framegen_enabled"),true)||Equals(get("dlssg_enabled"),true))
                throw new InvalidOperationException("Graphics+: SDR only. Disable HDR and frame generation or use Restore defaults.");
            if(aa!=0 && (Equals(get("dlss_enabled"),true)!=(aa==4) || Equals(get("fsr_enabled"),true)!=(aa==3) ||
               (aa==3 && Equals(get("fsr3_enabled"),false))))
                throw new InvalidOperationException("Reconstruction changed. Use Restore defaults and reselect the AA profile.");
            int flags=(aa==1||aa==2?aa:0)+4*sharp;
            if(flags!=0)e["TURISMO7_FILTER"]=flags.ToString();
            if((p==2 || p==3) && aa==2) {
                e.Remove("T7_FSR_WIDE"); e.Remove("T7_FSR_MODE");
                e["SHADGT_FSR_TEMPORAL"]=e["RYGT_FSR_GUEST_OUTPUT"]=e["RYGT_DLSS_GUEST_OUTPUT"]="0";
            }
            if(aa==3){e["T7_FSR_WIDE"]="1";e["T7_FSR_MODE"]="native";}
            if(aa>=3)e["SHADGT_UPSCALE_QUALITY"]="native";
            if((aa==3 || aa==4) && !Equals(get("upscale_quality"),"native"))
                throw new InvalidOperationException("Native AA: select Native in reconstruction settings.");
        }

        // FEAT-RT-348: scope expansion to the current window. No writes to game profiles.
        TableLayoutPanel graphicsProfiles,graphicsManual,graphicsPicture,graphicsExtras,graphicsExperimental,graphicsCache;
        DarkComboBox graphicsNative;
        Button graphicsBench;
        // FEAT-RT-350: retain stable profile IDs in saved settings and reports.
        static readonly string[] PresentModes={"Mailbox","Fifo","Immediate"};
        internal static Dictionary<string,object> ManualLevel(int group,int level) {
            if(level<0 || level>3)throw new ArgumentOutOfRangeException("level");
            switch(group) {
                case 0:return new Dictionary<string,object>{{"t7plus_texture",new[]{1,1,2,3}[level]},{"t7plus_af",level+1}};
                case 1:return new Dictionary<string,object>{{"shadow_map_size",new[]{"512","1024","2048","4096"}[level]},
                    {"shadow_range",new[]{"0.5","1","2","2"}[level]}};
                case 2:return new Dictionary<string,object>{{"no_spectators",level==0}};
                case 3:return new Dictionary<string,object>{{"t7_tone",new[]{0,1,2,1}[level]},{"t7_highlights",new[]{0,1,1,2}[level]}};
                default:throw new ArgumentOutOfRangeException("group");
            }
        }
        Action refreshManualLevels;
        internal static bool LargeCarReflections(Func<string,object> read) {
            string mode=read("ps4_pro_mode") as string;
            return (mode=="1080p" || UsesCheckerboard(mode,Equals(read("ps4_pro_checkerboard"),true))) &&
                !RenderResolution.SupportsWideScene(OutputSize(read));
        }
        void BuildManualLevels(Control box) {
            refreshManualLevels=null;
            if(ReadIntSetting("GPU","t7plus_profile",0)!=5)return;
            Func<string,string,string,string> tr=GraphicsLabel;
            string[] labels={tr("Textures","Texturas","Texturas"),tr("Shadows","Sombras","Sombras"),
                tr("Spectators","Espectadores","Público"),tr("Image treatment","Tratamento de imagem","Tratamiento de imagen")};
            string[] keys={"QuickTextures","QuickShadows","QuickCrowds","QuickColor"};
            var levels=new[]{tr("Low","Baixa","Baja"),tr("Medium","Média","Media"),tr("High","Alta","Alta"),"Ultra"};
            var gpu=ReadGpuSettings(root,GameInfo.GT7);
            Func<string,object> read=k=>gpu.ContainsKey(k)?gpu[k]:null;
            for(int i=0;i<labels.Length;i++) {
                int group=i;
                var combo=new DarkComboBox{Name=keys[i],Width=250,DropDownStyle=ComboBoxStyle.DropDownList};
                string[] choices=i==2?new[]{tr("Off","Desligados","No"),tr("On","Ligados","Sí")}:
                    i==3?new[]{"Original",tr("Soft","Suave","Suave"),tr("Warm","Quente","Cálido"),tr("Reduced highlights","Luzes reduzidas","Luces reducidas")}:levels;
                combo.Items.AddRange(choices);
                Action update=delegate {
                    int selected=-1;
                    for(int j=0;j<choices.Length;j++)
                        if(ManualLevel(group,j).All(kv=>Equals(read(kv.Key),kv.Value)))selected=j;
                    if(group==2)selected=Equals(read("no_spectators"),true)?0:1;
                    if(selected<0 && combo.Items.Count==choices.Length)combo.Items.Add(tr("Custom","Personalizado","Personalizado"));
                    combo.SelectedIndex=selected<0?choices.Length:selected;
                };
                update();
                refreshManualLevels+=update;
                combo.DropDown+=delegate {gpu=ReadGpuSettings(root,GameInfo.GT7);update();};
                combo.VisibleChanged+=delegate {if(combo.Visible){gpu=ReadGpuSettings(root,GameInfo.GT7);update();}};
                combo.SelectionChangeCommitted+=delegate {
                    if(combo.SelectedIndex<0 || combo.SelectedIndex>=choices.Length){update();return;}
                    gpu=ReadGpuSettings(root,GameInfo.GT7);
                    var patch=ManualLevel(group,combo.SelectedIndex);
                    UpdateGpuProfile(root,GameInfo.GT7,d=>{foreach(var pair in patch)d[pair.Key]=pair.Value;});
                    if(IsHandleCreated)BeginInvoke((Action)delegate {BuildPages();ShowSettings("Graphics",false);});
                };
                box.Controls.Add(new SettingRow(labels[i],combo));
            }
            var refresh=refreshManualLevels;
            refreshManualLevels=delegate {gpu=ReadGpuSettings(root,GameInfo.GT7);refresh();};
        }
        void BuildQuickGraphics(DarkComboBox method,DarkComboBox fg,DarkComboBox fps,Label note) {
            Func<string,string,string,string> tr=GraphicsLabel;
            var panel=graphicsProfiles;
            var native=graphicsNative;
            var scene=new DarkComboBox{Name="QuickResolution",DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
            bool copying=false;
            var gpu=ReadGpuSettings(root,GameInfo.GT7);
            Func<string,object> read=k=>gpu.ContainsKey(k)?gpu[k]:null;
            int aa=PlusAA(read);
            Action sync=delegate {
                if(scene.IsDisposed || native.IsDisposed || native.SelectedIndex<0 || copying)return;
                copying=true;
                try {
                    var output=OutputSize(read);
                    bool wide=NativeWideAA(read,output);
                    scene.Items.Clear();
                    if(wide || aa>=5) {
                        try {var size=wide?output:SuperSize(output,aa);
                            scene.Items.Add(size.Width+" × "+size.Height+(wide?" · Ultrawide":" · SSAA"));}
                        catch(InvalidOperationException){scene.Items.Add(tr("Unsupported","Não suportada","No compatible"));}
                        scene.SelectedIndex=0;scene.Enabled=false;
                    } else {
                        scene.Items.AddRange(native.Items.Cast<object>().ToArray());
                        scene.SelectedIndex=native.SelectedIndex;scene.Enabled=native.Enabled;
                    }
                } finally {copying=false;}
            };
            scene.SelectedIndexChanged+=delegate {if(!copying && scene.Enabled && scene.SelectedIndex>=0) native.SelectedIndex=scene.SelectedIndex;};
            native.SelectedIndexChanged+=delegate {sync();};
            native.EnabledChanged+=delegate {sync();};
            panel.VisibleChanged+=delegate {if(panel.Visible){gpu=ReadGpuSettings(root,GameInfo.GT7);sync();}};
            sync();
            panel.Controls.Add(new SettingRow("Render resolution",scene));
            method.Width=fg.Width=fps.Width=260;
            method.Enabled=aa==0;
            fg.Enabled=aa==0 || fg.SelectedIndex>0;
            fg.SelectedIndexChanged+=delegate {fg.Enabled=aa==0 || fg.SelectedIndex>0;};
            panel.Controls.Add(new SettingRow(tr("Image reconstruction","Reconstrução de imagem","Reconstrucción de imagen"),method));
            panel.Controls.Add(new SettingRow("Frame generation",fg));
            panel.Controls.Add(new SettingRow("Race frame rate",fps));
            panel.Controls.Add(note);
            var vs=new DarkComboBox{Name="GraphicsVSync",DropDownStyle=ComboBoxStyle.DropDownList,Width=260};
            vs.Items.AddRange(new[]{tr("Automatic","Automática","Automática")+" · Mailbox",tr("On","Ligada","Activada")+" · FIFO",tr("Off","Desligada","Desactivada")+" · Immediate"});
            vs.SelectedIndex=Math.Max(0,Array.IndexOf(PresentModes,read("present_mode") as string));
            vs.SelectionChangeCommitted+=delegate {WriteSetting("GPU","present_mode",PresentModes[vs.SelectedIndex]);};
            panel.Controls.Add(new SettingRow(tr("Vertical sync","Sincronização vertical","Sincronización vertical"),vs));
            var reset=new Button{Name="GraphicsRestore",Text=tr("Restore defaults","Restaurar padrões","Restaurar valores"),AutoSize=false,Width=190,Height=34,FlatStyle=FlatStyle.Flat,BackColor=Dark.Field,ForeColor=Color.White};
            reset.Click+=delegate {
                try {
                    WriteSetting("GPU","t7plus_profile",0);
                    BeginInvoke((Action)delegate {BuildPages();ShowSettings("Graphics",false);});
                } catch(Exception ex){MessageBox.Show(this,ex.Message);}
            };
            var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=true,Margin=new Padding(0,8,0,4)};
            actions.Controls.Add(graphicsBench);actions.Controls.Add(reset);
            panel.Controls.Add(actions);
            if(aa!=0)panel.Controls.Add(Hint(tr("Restore defaults to choose reconstruction or frame generation. Race filters require SDR.","Restaure os padrões para escolher reconstrução ou geração de quadros. Os filtros de corrida exigem SDR.","Restaura los valores para elegir reconstrucción o generación de fotogramas. Los filtros requieren SDR.")));
        }
        readonly HashSet<string> expandedGraphics=new HashSet<string>();
        string GraphicsLabel(string en,string pt,string es) {
            return state.Language==LauncherText.Portuguese?pt:state.Language==LauncherText.Spanish?es:en;
        }
        void GraphicsFold(Control header,string id,string title,params Control[] sections) {
            var toggle=new DarkCheckBox { Name=id, Text=GraphicsLabel("Show ","Mostrar ","Mostrar ")+title, AutoSize=true, Checked=expandedGraphics.Contains(id),
                Margin=new Padding(0,8,0,4) };
            Action update=delegate {
                if(toggle.Checked)expandedGraphics.Add(id);else expandedGraphics.Remove(id);
                foreach(var part in sections)part.Visible=toggle.Checked;
            };
            toggle.CheckedChanged+=delegate {update();};
            header.Controls.Add(toggle);
            update();
        }
        void BuildGraphicsPreview(Control box,TableLayoutPanel extras,Control graphicsPageForScene)
        {
            var previewControls=new Dictionary<string,DarkComboBox>();
            Action<string,string,string[],int> add = delegate(string key,string label,string[] choices,int initial) {
                var combo = new DarkComboBox { Name=key, DropDownStyle=ComboBoxStyle.DropDownList, Width=250, FlatStyle=FlatStyle.Flat };
                previewControls[key]=combo;
                combo.Items.AddRange(choices);
                bool profileRow=key=="t7plus_profile";
                int saved=ReadIntSetting("GPU",key,initial);
                if(profileRow) {
                    if(saved<1 || saved>5)combo.Items.Add("Original");
                    combo.SelectedIndex=saved>=1 && saved<=5?saved-1:5;
                } else combo.SelectedIndex=saved>=0 && saved<choices.Length?saved:initial;
                combo.SelectedIndexChanged+=delegate {
                    if(syncingPreview || combo.SelectedIndex<0) return;
                    try {
                        int value=profileRow?(combo.SelectedIndex+1)%6:combo.SelectedIndex;
                        if(key=="t7plus_aa" || key=="t7plus_profile") {
                            int chosen=value;
                            int profile=key=="t7plus_profile"?chosen:ReadIntSetting("GPU","t7plus_profile",0);
                            int method=profile==5?(key=="t7plus_aa"?chosen:ReadIntSetting("GPU","t7plus_aa",0)):profile==4?5:0;
                            if(method>=5) {
                                try {
                                    var current=ReadGpuSettings(root,GameInfo.GT7);
                                    SuperSize(OutputSize(k=>current.ContainsKey(k)?current[k]:null),method);
                                } catch(InvalidOperationException e) {
                                    syncingPreview=true;
                                    try{int old=ReadIntSetting("GPU",key,0);combo.SelectedIndex=profileRow?(old==0?5:old-1):old;}finally{syncingPreview=false;}
                                    MessageBox.Show(this,e.Message);return;
                                }
                            }
                        }
                        if(key=="t7plus_aa" && combo.SelectedIndex==4 && ReadIntSetting("GPU","t7plus_profile",0)==5) {
                            var device=PreviewAdapter(root);
                            if(!CanUseDlss(device)||!SceneDlssAvailable(root,k=>null,null)) {
                                syncingPreview=true;
                                try {combo.SelectedIndex=ReadIntSetting("GPU",key,0);} finally {syncingPreview=false;}
                                MessageBox.Show(this,DlssIssue(device,false,false,state.Language));return;
                            }
                        }
                        WriteSetting("GPU",key,value);
                        if(refreshManualLevels!=null && (key=="t7_tone" || key=="t7_highlights"))refreshManualLevels();
                        if(IsHandleCreated && (key=="t7plus_profile" || key=="t7plus_aa" || key=="t7plus_af")) BeginInvoke((Action)delegate { BuildPages(); ShowSettings("Graphics",false); });
                    }
                    catch(Exception ex){MessageBox.Show(this,ex.Message);}
                };
                box.Controls.Add(new SettingRow(label,combo));
            };
            Func<string,string,string,string> txt=(en,pt,es)=>state.Language==LauncherText.Portuguese?pt:state.Language==LauncherText.Spanish?es:en;
            var adapter=PreviewAdapter(root);
            int suggested=SuggestedProfile(adapter);
            var profileGpu=ReadGpuSettings(root,GameInfo.GT7);
            Size targetSize=OutputSize(k=>profileGpu.ContainsKey(k)?profileGpu[k]:null);
            int recorded=CalibratedFps(root,RaceDevice(adapter,targetSize));
            if(recorded>0)suggested=Math.Min(suggested,PreviewTier((int)(adapter.LocalBytes>>30),Environment.ProcessorCount,(long)targetSize.Width*targetSize.Height,recorded));
            string badge=txt(" (recommended)"," (recomendado)"," (recomendado)");
            add("t7plus_profile",txt("Graphics profile","Perfil gráfico","Perfil gráfico"),new[]{txt("Performance","Desempenho","Rendimiento")+(suggested==1?badge:""),txt("Balanced","Equilibrado","Equilibrado")+(suggested==2?badge:""),txt("Fidelity","Fidelidade","Fidelidad")+(suggested==3?badge:""),"Ultra",txt("Custom","Personalizado","Personalizado")},0);
            // FEAT-RT-365: hardware context is advisory. Reuse the profile's existing apply path.
            var hardware=new Button{Name="T7Hardware",Text=txt("Hardware and recommendation","Hardware e recomendação","Hardware y recomendación"),Width=290,Height=36,FlatStyle=FlatStyle.Flat,ForeColor=Dark.Text};
            hardware.Click+=delegate {
                var monitor=Screen.FromControl(this);
                var screen=monitor.Bounds;
                var displayMode=new DevMode {Size=(ushort)System.Runtime.InteropServices.Marshal.SizeOf(typeof(DevMode))};
                string refresh=EnumDisplaySettings(monitor.DeviceName,-1,ref displayMode) && displayMode.DisplayFrequency>1?" · "+displayMode.DisplayFrequency+" Hz":"";
                string model=Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")??"CPU";
                string device=adapter==null?"—":adapter.Name+" · "+(adapter.LocalBytes/(1024.0*1024*1024)).ToString("0.0")+" GiB · Vulkan "+((adapter.ApiVersion>>22)&127)+"."+((adapter.ApiVersion>>12)&1023);
                var picker=previewControls["t7plus_profile"];
                string report=model+" · "+Environment.ProcessorCount+" "+txt("threads","threads","hilos")+"\nRAM · "+InstalledRamGb()+" GiB\nGPU · "+device+"\nMonitor · "+screen.Width+" × "+screen.Height+refresh;
                if(picker==null || !picker.Enabled || adapter==null){MessageBox.Show(this,report,"Turismo7");return;}
                if(recorded>0)report+="\n"+txt("Recent races","Corridas recentes","Carreras recientes")+" · "+recorded+" FPS · "+targetSize.Width+" × "+targetSize.Height;
                report+="\n\n"+picker.Items[suggested-1]+"\n"+txt("Estimate based on GPU and memory. Apply profile?","Estimativa baseada na GPU e memória de vídeo. Aplicar perfil?","Estimación basada en GPU y memoria de vídeo. ¿Aplicar perfil?");
                if(MessageBox.Show(this,report,"Turismo7",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)picker.SelectedIndex=suggested-1;
            };
            box.Controls.Add(hardware);
            Control primary=box;
            box=graphicsManual;
            add("t7plus_aa",txt("Race AA","Antisserrilhado","Antialiasing"),new[]{"Original","FXAA","MLAA","FSR 3.1 Native AA","NVIDIA DLAA","SSAA 125%","SSAA 150%","SSAA 200%"},0);
            box=extras;
            // TextureSharpness is the single editable LOD control, including legacy custom profiles.
            add("t7plus_af",txt("Surface filtering","Filtro de superfícies","Filtro de superficies"),new[]{"Original","GT7","4×","8×","16×"},0);
            box=graphicsManual;
            add("t7plus_sharp",txt("Adaptive sharpening","Nitidez adaptativa","Nitidez adaptativa"),new[]{"Original",txt("Low","Baixa","Baja"),txt("Medium","Média","Media"),txt("High","Alta","Alta")},0);
            BuildManualLevels(graphicsManual);
            box=primary;
            int plus=PlusMode(k=>ReadIntSetting("GPU",k,0),"t7plus_profile",5);
            string[] summary={
                txt("Uses your saved settings.","Usa os ajustes salvos.","Usa los ajustes guardados."),
                "FXAA  ·  AF 8×",
                "MLAA  ·  AF 8×  ·  "+txt("Low sharpening","Nitidez baixa","Nitidez baja"),
                "MLAA  ·  AF 16×  ·  "+txt("Medium sharpening","Nitidez média","Nitidez media"),
                txt("SSAA renders 125% on each axis. Higher GPU load.","O SSAA usa 125% em cada eixo e exige mais da GPU.","SSAA usa un 125% por eje y exige más a la GPU."),
                txt("Adjust filters and scene settings separately.","Ajuste os filtros e os detalhes da cena separadamente.","Ajusta los filtros y la escena por separado.")
            };
            var info=Hint(summary[plus]); info.Name="GraphicsPlusSummary";info.ForeColor=Dark.AccentText;
            box.Controls.Add(info);
            Label sceneSummary=null;
            if(FixedPlus(plus)) {
                sceneSummary=Hint("");
                sceneSummary.Name="GraphicsSceneSummary";
                box.Controls.Add(sceneSummary);
            }
            box=extras;
            var bench=new Button{Name="GraphicsBenchmark",Text="Benchmark",Width=190,Height=34,FlatStyle=FlatStyle.Flat,BackColor=Dark.Field,ForeColor=Color.White};
            bench.Click+=delegate {try {ShowBenchmark();}catch(Exception ex){MessageBox.Show(ex.Message);}};
            graphicsBench=bench;
            var checkFiles=new Button{Text=GraphicsLabel("Check binaries","Verificar binários","Verificar binarios"),AutoSize=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
            checkFiles.Click+=async delegate {
                checkFiles.Enabled=false;
                try {
                    var files=await System.Threading.Tasks.Task.Run(()=>CheckBinaries(AppDomain.CurrentDomain.BaseDirectory));
                    if(!checkFiles.IsDisposed)MessageBox.Show(this,files.Length==0?"SHA256SUMS.txt ✓":
                        GraphicsLabel("Missing, changed or unreadable","Ausentes, alterados ou ilegíveis","Ausentes, modificados o ilegibles")+" ("+files.Length+")"+Environment.NewLine+
                        string.Join(Environment.NewLine,files.Take(12)),"Turismo7");
                } catch(Exception ex){MessageBox.Show(ex.Message);}
                finally { if(!checkFiles.IsDisposed)checkFiles.Enabled=true; }
            };
            box.Controls.Add(new SettingRow("SHA-256",checkFiles));
            // FEAT-RT-358. Flat and VR mirrors are independent of reflection settings.
            AddHudChoice(extras,null,"t7_monitor_mirror",GraphicsLabel("Monitor mirrors (test)","Retrovisores no monitor (teste)","Retrovisores en monitor (prueba)"),0,new[]{"Auto","1.5×","2×"});
            AddHudChoice(extras,null,"t7_spray",GraphicsLabel("Adaptive spray and smoke (monitor, test)","Spray e fumaça adaptativos (monitor, teste)","Agua y humo adaptativos (monitor, prueba)"),0,
                    new[]{"Auto",GraphicsLabel("Low","Baixo","Bajo"),GraphicsLabel("Medium","Médio","Medio"),GraphicsLabel("High","Alto","Alto")});
            BuildExperimentalGraphics(adapter);
            box.Controls.Add(ProfileButton(3,Translate));
            var actions=new FlowLayoutPanel{AutoSize=true,WrapContents=false};
            var importImage=new Button{Text=LocalText("Import","Importar"),AutoSize=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
            var exportImage=new Button{Text=LocalText("Export","Exportar"),AutoSize=true,FlatStyle=FlatStyle.Flat,ForeColor=Color.White};
            actions.Controls.AddRange(new Control[]{importImage,exportImage});
            box.Controls.Add(new SettingRow("Turismo7 · JSON",actions));
            exportImage.Click+=delegate{
                try{
                    using(var pick=new SaveFileDialog{Filter="Turismo7 |*.json",FileName="Turismo7-Graphics.json",DefaultExt="json",RestoreDirectory=true})
                        if(pick.ShowDialog(this)==DialogResult.OK)PortableProfile.Write(pick.FileName,PortableProfile.GraphicsJson(LoadConfig()));
                }catch(Exception ex){MessageBox.Show(this,ex.Message);}
            };
            importImage.Click+=delegate{
                try{
                    using(var pick=new OpenFileDialog{Filter="Turismo7 |*.json",RestoreDirectory=true}){
                        if(pick.ShowDialog(this)!=DialogResult.OK)return;
                        if(new FileInfo(pick.FileName).Length>8192)throw new InvalidDataException("8 KiB");
                        var config=LoadConfig();
                        string old=PortableProfile.GraphicsJson(config);
                        PortableProfile.ApplyGraphics(config,File.ReadAllText(pick.FileName));
                        if(MessageBox.Show(this,importImage.Text+" · "+pick.SafeFileName+"?","Turismo7",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
                        PortableProfile.Write(Path.Combine(root,"launcher","Graphics","BeforeImport-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".json"),old);
                        PortableProfile.Write(ConfigPath,PortableProfile.Json(config));
                        BeginInvoke((Action)delegate{BuildPages();ShowSettings("Graphics",false);});
                    }
                }catch(Exception ex){MessageBox.Show(this,ex.Message);}
            };
            var detail=new DarkComboBox {Name="t7_detail",Width=250,DropDownStyle=ComboBoxStyle.DropDownList};
            detail.Items.AddRange(new[]{"Off","On"});
            detail.SelectedIndex=ReadSetting("GPU","t7_detail",false)?1:0;
            detail.SelectedIndexChanged+=delegate { WriteSetting("GPU","t7_detail",detail.SelectedIndex==1); };
            box.Controls.Add(new SettingRow(LocalText("SDR race vibrance and sharpening","Cores e nitidez em corridas SDR"),detail));
            add("t7_af","Anisotropic filtering",new[]{"Follow profile","Game default","4x","8x","16x"},0);
            add("t7_highlights","SDR highlight reduction",new[]{"Off","Moderate","Strong"},1);
            add("t7_tone","SDR color",new[]{"Original","Soft contrast","Warm contrast"},0);
            add("t7_wide","Ultrawide FSR 3.1",new[]{"Native (original)","Native AA (test)","Quality (test)","Adaptive (next launch)","Follow reconstruction"},0);
            add("t7_sharp","SDR race sharpening",new[]{"Automatic","Off","Low","Medium","High"},0);
            add("t7_parallel","Parallel Vulkan recording",new[]{"Off","Experimental"},0);
            box.Controls.Add(Hint(txt("Parallel recording is experimental. Check for visual artifacts.","A gravação paralela é experimental e pode causar falhas visuais.","La grabación paralela es experimental y puede causar errores visuales.")));
            refreshPreviewOptions=delegate {
                if(detail.IsDisposed)return;
                int savedWide=ReadIntSetting("GPU","t7_wide",0);
                if(savedWide>=0 && savedWide<=4 && !syncingPreview) {
                    syncingPreview=true;
                    try { previewControls["t7_wide"].SelectedIndex=savedWide; }
                    finally { syncingPreview=false; }
                }
                var settings=ReadGpuSettings(root,GameInfo.GT7);
                Func<string,object> get=k=>settings.ContainsKey(k)?settings[k]:null;
                if(refreshManualLevels!=null && !syncingPreview)refreshManualLevels();
                if(sceneSummary!=null && !syncingPreview) {
                    var scene=GraphicsScene(get);
                    sceneSummary.Text="LOD "+scene("texture_lod_bias")+" · "+txt("Shadows ","Sombras ","Sombras ")+scene("shadow_map_size")+" · "+
                    txt("Range ","Alcance ","Alcance ")+scene("shadow_range")+"× · "+
                    txt("Wet road ","Pista molhada ","Pista mojada ")+scene("wet_mirror_smooth")+"× · "+
                    txt("Car reflections ","Reflexos dos carros ","Reflejos del coche ")+scene("cube_pixels")+" · "+
                    txt("Crowds ","Público ","Público ")+(Equals(scene("no_spectators"),true)?txt("off","desligado","no"):txt("on","ligado","sí"));
                    var cube=graphicsPageForScene.Controls.Find("CarReflections",true).OfType<ComboBox>().FirstOrDefault();
                    if(cube!=null && !cube.Enabled) {
                        syncingPreview=true;
                        try {cube.SelectedIndex=PictureSettings.For(GameKind.GT7).First(x=>x.Name=="CarReflections").Selected(scene);}
                        finally {syncingPreview=false;}
                    }
                }
                bool sdr=!Equals(get("hdr_allowed"),true);
                bool wide=RenderResolution.UseNativeGt7Ultrawide(false,get("screen_aspect") as string??"auto",OutputSize(get));
                previewControls["t7_wide"].Enabled=wide && sdr && Equals(get("fsr_enabled"),true) &&
                    !Equals(get("fsr3_enabled"),false) && !Equals(get("framegen_enabled"),true) && !Equals(get("dlssg_enabled"),true) &&
                    File.Exists(Path.Combine(root,"amd_fidelityfx_vk.dll"));
                detail.Enabled=previewControls["t7_tone"].Enabled=previewControls["t7_highlights"].Enabled=sdr;
                previewControls["t7_sharp"].Enabled=sdr && detail.SelectedIndex==1;
            };
            refreshPreviewOptions();
            bool fixedAf=plus>0 && (plus!=5 || previewControls["t7plus_af"].SelectedIndex>0);
            previewControls["t7_af"].Parent.Visible=!fixedAf;
        }

        Action<VulkanDevice> refreshExperimentalAdapter;
        static bool SupportsParallelOption(VulkanDevice gpu) {
            return gpu!=null && gpu.VendorId==0x10de;
        }

        void BuildExperimentalGraphics(VulkanDevice adapter) {
            var panel=graphicsExperimental;
            var mode=new DarkComboBox {Name="VulkanMode",Width=250,DropDownStyle=ComboBoxStyle.DropDownList,AccessibleName="Vulkan"};
            compatibilityMode=mode;
            mode.Items.AddRange(new[]{
                GraphicsLabel("Default","Padrão","Predeterminado"),
                GraphicsLabel("Compatibility","Compatibilidade","Compatibilidad"),
                GraphicsLabel("Maximum compatibility","Compatibilidade máxima","Compatibilidad máxima")});
            FitGpuChoice(mode);
            mode.SelectedIndex=(int)CurrentVulkanMode();
            panel.Controls.Add(new SettingRow("Vulkan",mode));
            var hint=Hint("");
            hint.Name="VulkanModeHint";
            panel.Controls.Add(hint);
            var pacing=AddHudChoice(panel,null,"t7_submit",GraphicsLabel("GPU submission (monitor)","Envio à GPU (monitor)","Envío a la GPU (monitor)"),0,
                new[]{GraphicsLabel("Automatic","Automático","Automático"),GraphicsLabel("Earlier","Antecipado","Anticipado"),GraphicsLabel("Larger batches","Lotes maiores","Lotes mayores")});
            panel.Controls.Add(Hint(GraphicsLabel("Earlier submission can reduce GPU idle time. Larger batches reduce CPU submissions. Compare frame times before keeping a change.",
                "O envio antecipado pode reduzir a espera da GPU. Lotes maiores reduzem os envios da CPU. Compare o tempo por quadro antes de manter a mudança.",
                "El envío anticipado puede reducir la espera de la GPU. Los lotes mayores reducen los envíos de la CPU. Compara el tiempo por cuadro.")));
            AddHudChoice(panel,null,"t7_cache_policy",GraphicsLabel("Graphics cache","Cache gráfico","Caché gráfica"),0,
                new[]{GraphicsLabel("Automatic","Automático","Automático"),GraphicsLabel("Lower memory use","Reduzir uso de memória","Reducir uso de memoria"),GraphicsLabel("Reserve CPU cores","Reservar núcleos da CPU","Reservar núcleos de CPU")});
            var particles=AddHudChoice(panel,null,"t7_particles",GraphicsLabel("Particle queue","Fila de partículas","Cola de partículas"),0,
                    new[]{"Auto",GraphicsLabel("Graphics","Gráfica","Gráfica"),GraphicsLabel("Separate graphics lists","Listas gráficas separadas","Listas gráficas separadas")});
            var threads=new DarkCheckBox {
                Name="T7Recorders",AutoSize=true,ForeColor=Dark.Text,Margin=new Padding(3,16,3,3),
                Text=GraphicsLabel("Parallel rendering (NVIDIA)","Renderização paralela (NVIDIA)","Renderizado paralelo (NVIDIA)"),
                Checked=ReadIntSetting("GPU","t7_recorders",1)==3
            };
            threads.CheckedChanged+=delegate {WriteSetting("GPU","t7_recorders",threads.Checked?3:1);};
            panel.Controls.Add(threads);
            var threadHint=Hint(GraphicsLabel(
                "Uses three CPU threads to prepare graphics commands. May improve FPS or cause visual artifacts. Monitor only. More than six CPU cores recommended.",
                "Usa três threads da CPU para preparar comandos gráficos. Pode melhorar o FPS ou causar falhas visuais. Somente em monitor. Recomenda-se uma CPU com mais de seis núcleos.",
                "Usa tres hilos de la CPU para preparar comandos gráficos. Puede mejorar los FPS o causar errores visuales. Solo en monitor. Se recomiendan más de seis núcleos."));
            threadHint.Name="T7RecordersHint";
            panel.Controls.Add(threadHint);
            Action updateMode=delegate {
                var current=(VulkanMode)mode.SelectedIndex;
                particles.Enabled=current==VulkanMode.Standard;
                pacing.Enabled=current==VulkanMode.Standard;
                threads.Enabled=current!=VulkanMode.Maximum;
                hint.Text=current==VulkanMode.Standard
                    ? GraphicsLabel("Uses your graphics settings.","Usa suas configurações gráficas.","Usa tus ajustes gráficos.")
                    : current==VulkanMode.Compatibility
                    ? GraphicsLabel("Disables async compute and the separate particle queue. FPS may drop.",
                        "Desativa o processamento assíncrono e a fila separada de partículas. Pode reduzir o FPS.",
                        "Desactiva el cálculo asíncrono y la cola separada de partículas. Puede reducir los FPS.")
                    : GraphicsLabel("Also disables parallel recording and the separate culling queue. Saved choices are preserved.",
                        "Além das restrições de compatibilidade, desativa a gravação paralela e a fila separada de descarte de objetos. Preserva as escolhas salvas.",
                        "También desactiva la grabación paralela y la cola separada de descarte. Conserva tus ajustes.");
            };
            updateMode();
            bool restoring=false;
            mode.SelectedIndexChanged+=delegate {
                if(restoring || mode.SelectedIndex<0)return;
                var choice=(VulkanMode)mode.SelectedIndex;
                try {
                    UpdateGpuProfile(root,GameInfo.GT7,gpu=>{
                        gpu["t7_single_queue"]=choice==VulkanMode.Compatibility?1:0;
                        gpu["t7_compatibility"]=choice==VulkanMode.Maximum;
                    });
                } catch(Exception ex) {
                    restoring=true;
                    try {mode.SelectedIndex=(int)CurrentVulkanMode();}finally{restoring=false;}
                    MessageBox.Show(this,ex.Message,"Turismo7");
                }
                updateMode();
            };
            refreshExperimentalAdapter=gpu=>{
                threads.Visible=threadHint.Visible=SupportsParallelOption(gpu);
            };
            refreshExperimentalAdapter(adapter);
        }

        internal static void ApplyExperimentalGraphics(ProcessStartInfo start,VulkanDevice gpu,bool parallel,bool singleQueue) {
            var env=start.EnvironmentVariables;
            if(parallel && SupportsParallelOption(gpu) && !env.ContainsKey("SHADGT_RECORDERS"))
                env["SHADGT_RECORDERS"]="3";
            if(singleQueue) {
                env["SHADGT_ASYNC_COMPUTE"]="0";
                env["SHADGT_VR_PARTICLE_QUEUE"]="0";
            }
        }

        internal static int PreviousRaceFps(string home)
        {
            try {
                string folder=Path.Combine(home,"logs",GameInfo.GT7.TitleId);
                if(!Directory.Exists(folder)) return 0;
                foreach(var file in Directory.GetFiles(folder,"stderr*.log").OrderByDescending(File.GetLastWriteTimeUtc).Take(4)) {
                    long frames=0,ms=0;
                    using(var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                    using(var input=new StreamReader(stream)) {
                        if(stream.Length>2097152) stream.Seek(-2097152,SeekOrigin.End);
                        string line;
                        while((line=input.ReadLine())!=null) {
                            if(!line.StartsWith("[T7-GFX] frames=300 ms=",StringComparison.Ordinal))continue;
                            int t;
                            if(int.TryParse(line.Split(' ')[2].Substring(3),out t) && t>=1000 && t<=150000){frames+=300;ms+=t;}
                        }
                    }
                    if(frames>=600) return (int)Math.Round(frames*1000.0/ms);
                }
            } catch(IOException) {} catch(UnauthorizedAccessException) {}
            return 0;
        }

        internal static int PreviewTier(int gb,int threads,long pixels,int fps)
        {
            if(gb<6 || threads<8 || pixels>5000000 || (fps>0 && fps<53))return 1;
            if(gb>=10 && threads>=12 && pixels<=3700000 && fps>=60)return 3;
            return 2;
        }

        internal static void ConfigureGraphicsPreview(ProcessStartInfo start,string home,Func<string,object> get)
        {
            Func<string,int,int> choice=delegate(string key,int max){
                int i;return int.TryParse(Convert.ToString(get(key)),out i)&&i>=0&&i<=max?i:0;
            };
            int profile=choice("t7_profile",7),af=choice("t7_af",4),wide=choice("t7_wide",4);
            var selectedGpu=PreviewAdapter(home);
            int gb=selectedGpu==null?0:(int)(selectedGpu.LocalBytes>>30),threads=Environment.ProcessorCount,fps=PreviousRaceFps(home);
            Size output=OutputSize(get);
            int tier=profile==0?PreviewTier(gb,threads,(long)output.Width*output.Height,fps):profile>=6?4:profile;
            var e=start.EnvironmentVariables;
            e["TURISMO7_GRAPHICS"]=tier.ToString();
            e["TURISMO7_FIDELITY"]=(get("t7_detail") is bool ? Equals(get("t7_detail"),true) : profile>=6)?"1":"0";
            e["TURISMO7_SDR_HIGHLIGHTS"]=get("t7_highlights")==null?"1":choice("t7_highlights",2).ToString();
            e["TURISMO7_SDR_TONE"]=choice("t7_tone",2).ToString();
            if(tier!=5) {
                // Picture and Pro settings have already been applied from the same
                // saved values shown in both views. Never override them at launch.
                e["SHADGT_SAMPLER_CACHE"]="1";
                e["SHADGT_IMAGE_RECYCLE"]="1";
                // PERF-RT-344: restore 3.0 cache budgets and allow the renderer to schedule race preload.
                e["SHADGT_IMAGE_RECYCLE_MB"]=gb>=10?"384":gb>=6?"192":"96";
                e["SHADGT_PRECOMPILE_KEEP"]=gb>=10?"3072":gb>=6?"1536":"768";
                e["SHADGT_NATIVE_PREPARE_WORKERS"]=Math.Max(1,Math.Min(PreloadWidth(gb,threads),Math.Min(6,threads/3))).ToString();
            }
            int budget=choice("t7_cache_policy",2);
            if(budget==1) {
                e["SHADGT_IMAGE_RECYCLE_MB"]=gb>=10?"192":gb>=6?"96":"48";
                e["SHADGT_PRECOMPILE_KEEP"]=gb>=10?"1536":gb>=6?"768":"384";
            } else if(budget==2) {
                e["SHADGT_NATIVE_PREPARE_WORKERS"]=Math.Max(1,Math.Min(PreloadWidth(gb,threads),Math.Min(4,threads/5))).ToString();
            }
            if(af!=0 || tier!=5)e["SHADGT_ANISOTROPY"]=af==0?new[]{"","4","8","16","16"}[tier]:new[]{"","0","4","8","16"}[af];
            e["TURISMO7_SHARP"]=choice("t7_sharp",4).ToString();
            if(Equals(get("fsr_enabled"),true) && Equals(get("fsr3_enabled"),false) && !Equals(get("rcas_enabled"),false))
                e["TURISMO7_SPATIAL_RCAS"]="1";
            if(UseWideTemporal(wide,RenderResolution.SavedDlssMode(false,get)) && Equals(get("fsr_enabled"),true) && !Equals(get("fsr3_enabled"),false)) {
                e["T7_FSR_WIDE"]="1";
                e["T7_FSR_MODE"]=WideQuality(wide,RenderResolution.SavedDlssMode(false,get),fps,tier);
            }
            if(choice("t7_parallel",1)==1){
                e["SHADGT_PARALLEL_RECORDING"]="1";
                e["SHADGT_PARALLEL_WORKERS"]=Math.Max(1,Math.Min(4,threads/4)).ToString();
            }
            AppendSetupLog(home,GameInfo.GT7.TitleId,"T7-GFX profile="+profile+" tier="+tier+" previousFPS="+fps+
                " fidelity="+e["TURISMO7_FIDELITY"]+" shadows="+(e["SHADGT_GT7_SHADOW_MAP_SIZE"]??"1024")+" wet="+(e["SHADGT_WET_REFLECTIONS"]=="0"?"off":e["SHADGT_GT7_WET_MIRROR_SMOOTH"]??(e["SHADGT_GT7_WET_MIRROR_STEPS"]=="-1"?"0.5":"1"))+" cube="+(e["SHADGT_GT7_CUBE_PIXELS"]??"256")+" threads="+threads+" memoryGB="+gb+" AF="+e["SHADGT_ANISOTROPY"]+" highlights="+e["TURISMO7_SDR_HIGHLIGHTS"]+" SDR="+e["TURISMO7_SDR_TONE"]+" FSR="+e["T7_FSR_MODE"]);
        }

        internal static void ConfigurePreparation(ProcessStartInfo start, object setting)
        {
            int value;
            if (!int.TryParse(Convert.ToString(setting), out value) || value < 0 || value > 4) value = 0;
            var env = start.EnvironmentVariables;
            env["TURISMO7_SHADER_MODE"] = new[] { "auto", "full", "demand", "menu", "catalog" }[value];
            if (value == 4) {
                env["SHADGT_PREPARE_SHADERS"] = "auto";
                env["SHADGT_PREPARE_ONE_RUN"] = "1";
                env["SHADGT_PREPARE_BUILD_CAP"] = "16";
                env["SHADGT_PREPARE_STEP_FLUSH"] = "1";
                env["SHADGT_PREPARE_STEP_SETTLE_MS"] = "2000";
                env["SHADGT_PREPARE_RECORD"] = "1";
                env["SHADGT_MANIFEST_RECORD"] = "1";
                env["SHADGT_PREPARE_LEAVE_OUT"] = "";
            }
            if (value == 3) env["SHADGT_PRECOMPILE_START_GATE"] = "0";
            foreach (var key in new[] { "PREWARM", "MANIFEST_PRETRANSLATE", "PRECOMPILE_COMPUTE",
                                        "WARM_COMPUTE", "PRECOMPILE_ONCE" })
                if (!env.ContainsKey("SHADGT_" + key)) env["SHADGT_" + key] = value == 2 ? "0" : "1";
        }

        static object GpuSetting(string root, string key)
        {
            object value;
            return ReadGpuSettings(root, GameInfo.GT7).TryGetValue(key, out value) ? value : null;
        }

        /// A setting from a section of the game's settings file, or null.
        static object GameSetting(string root, string section, string key)
        {
            try
            {
                string path = GameInfo.GT7.ConfigPath(root);
                var config = new System.Web.Script.Serialization.JavaScriptSerializer()
                    .DeserializeObject(File.ReadAllText(path)) as Dictionary<string, object>;
                object found, value;
                var part = config != null && config.TryGetValue(section, out found) ? found as Dictionary<string, object> : null;
                if (part != null && part.TryGetValue(key, out value)) return value;
            }
            catch { }
            return null;
        }


        /// The shader cache limit in MB for RYGT_DRIVER_CACHE_MAX_MB: -1 unlimited, 0 off, 2 GB unless set.
        static long DriverCacheMaxMb(string root)
        {
            if (GpuSetting(root, "driver_cache_unlimited") is bool && (bool)GpuSetting(root, "driver_cache_unlimited")) return -1;
            object gb = GpuSetting(root, "driver_cache_gb");
            int size = gb is int ? Math.Max(0, Math.Min(100, (int)gb)) : 2;
            return size * 1024L;
        }


        /// The race frame rates offered (GPU.race_fps_lock). Keep in step with recomplauncher.json and
        /// core/libs/prx/libc/src/LaunchDefaults.cpp.
        internal static readonly int[] RaceFrameRates = { 30, 60, 90, 120, 144, 240 };

        /// A saved race frame rate, 30 unless it is one of those offered.
        internal static int OfferedRaceFrameRate(object saved)
        {
            return saved is int && Array.IndexOf(RaceFrameRates, (int)saved) >= 0 ? (int)saved : 30;
        }

        /// What the renderer gets for a race frame rate. Up to 60 the game's own race is locked to it. Above,
        /// the race shows up to that many pictures a second (FEAT-GT7-317; 60 is the game's own), and the lock
        /// is for what stays at 60 then.
        internal static void SetRaceFrameRate(System.Collections.Specialized.StringDictionary environment, int rate)
        {
            environment["SHADGT_FPS_LOCK"] = Math.Min(rate, 60).ToString();
            environment["SHADGT_RACE_RATE"] = Math.Max(rate, 60).ToString();
        }


        /// GPU.dlssg_frames from the game's settings: DLSS generated frames a game frame (1-5).
        static int DlssgFrames(string root)
        {
            try
            {
                string path = GameInfo.GT7.ConfigPath(root);
                var config = new System.Web.Script.Serialization.JavaScriptSerializer()
                    .DeserializeObject(File.ReadAllText(path)) as Dictionary<string, object>;
                object found, value;
                var gpu = config != null && config.TryGetValue("GPU", out found) ? found as Dictionary<string, object> : null;
                if (gpu != null && gpu.TryGetValue("dlssg_frames", out value) && value is int)
                    return Math.Max(1, Math.Min(5, (int)value));
            }
            catch { }
            return 1;
        }


        /// A DLL's file version ("310.9.16"), or "?" when it has none.
        static string FileVersion(string path)
        {
            try
            {
                var info = FileVersionInfo.GetVersionInfo(path);
                return info.FileMajorPart + "." + info.FileMinorPart + "." + info.FileBuildPart;
            }
            catch (Exception) { return "?"; }
        }


        // FEAT-GT7-312: import a snapshot into a separate RyGT installation.
        internal static partial class SaveImport173
        {
            static string Record(string root)
            {
                return Path.Combine(GameInfo.GT7.OwnFolder(root, "convert"), "offline-patch.txt");
            }

            internal static void Guard(string root, bool newer, Action<string> warn = null)
            {
                if (!newer)
                {
                    // A setup stamp can outlive a restored save. Probe both locations
                    // read-only, including installs reached through a junction.
                    foreach (string parent in new[] { Slot(root), root })
                    {
                        string folder = Path.Combine(parent, "_sd", "gt7offline");
                        if (Gt7SaveLayout.Confirmed173(Path.Combine(folder, "gt7save.bin")))
                            throw new InvalidDataException("GT7 1.73 save detected. Use GT7 saves > Roll back save before opening 1.71.");
                    }
                    return;
                }

                string stamp = File.Exists(Record(root)) ? File.ReadAllText(Record(root)).Trim() : "";
                bool owned = stamp == Gt7Update173.Stamp + "-names171" ||
                    stamp.StartsWith(Gt7Update173.Stamp + "-names171|", StringComparison.Ordinal) ||
                    stamp == "setup-incomplete-173";
                if (Directory.Exists(Path.Combine(root, "_sd")) || Directory.Exists(Path.Combine(root, "download0")))
                    throw new InvalidDataException("Legacy saves found. Set up 1.73 in a fresh Turismo7 folder and import a copy."); // FIX-RT-315

                // The setup stamp can disappear or outlive a restored save. Never trust it alone.
                string offline = Offline(Slot(root));
                if (!Directory.Exists(offline)) return;
                foreach (string file in new[] { "gt7s173.bin", "milest_173.bin", "gt7s173.tmp", "milest_173.tmp" })
                    if (File.Exists(Path.Combine(offline, file)))
                        throw new InvalidDataException("Use the latest launcher to migrate this older 1.73 save.");
                string progress = Path.Combine(offline, "gt7save.bin");
                if (File.Exists(progress))
                {
                    bool? newerSave = Gt7SaveLayout.ProbeForPlay(progress);
                    if (newerSave == false)
                        throw new InvalidDataException("GT7 1.71 save detected. Use GT7 saves to convert it before starting 1.73.");
                    if (!newerSave.HasValue && warn != null)
                        warn("Unknown gt7save.bin layout. The launcher left the save unchanged. " +
                            "The game may overwrite it. Back up your save before playing.\n\n" + progress);
                    return;
                }
                if (!owned && Directory.EnumerateFileSystemEntries(offline).Any())
                    throw new InvalidDataException("Existing GT7 save found. Use a fresh Turismo7 folder for 1.73 and import the save there."); // FIX-RT-315
            }

            // FEAT-GT7-312: managed saves may live under a junction or Wine mount. Stop before
            // the shared parent, but still check the entire tree being changed.
            // External imports and relocation retain the full ancestor check.
            static void CheckPath(string path, string stopBefore = null)
            {
                for (var entry = new DirectoryInfo(path); entry != null; entry = entry.Parent)
                {
                    if (String.Equals(entry.FullName, stopBefore, StringComparison.OrdinalIgnoreCase)) break;
                    if ((entry.Attributes & FileAttributes.ReparsePoint) != 0)
                        throw new InvalidDataException("Select local folders without links or junctions.");
                }
            }

            static void CheckEmpty(string path)
            {
                CheckPath(path);
                if (Directory.EnumerateFiles(path).Any())
                    throw new InvalidDataException("Existing save data. Use a fresh Turismo7 1.73 folder."); // FIX-RT-315
                foreach (string child in Directory.EnumerateDirectories(path)) CheckEmpty(child);
            }

            static void CheckDestination(string root, string target)
            {
                if (!Gt7Update173.UsesStandardNames(Record(root)))
                    throw new InvalidDataException("Run Set up for GT7 1.73 first.");
                if (IsGameRunning()) throw new InvalidDataException("Close GT7 before importing.");
                Guard(root, true);
                if (Slot(root) != target) throw new InvalidDataException("The active save folder changed. Select it again.");
                SafeCreate(target);
                CheckEmpty(target);
            }

            static Dictionary<string, long> Inventory(string source)
            {
                CheckPath(source, Path.GetDirectoryName(source));
                var pending = new Stack<string>();
                var files = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                pending.Push("");
                while (pending.Count > 0)
                {
                    string relative = pending.Pop();
                    foreach (var entry in new DirectoryInfo(Path.Combine(source, relative)).EnumerateFileSystemInfos())
                    {
                        if ((entry.Attributes & FileAttributes.ReparsePoint) != 0 ||
                            entry.Name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
                            entry.Name.EndsWith(".partial", StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("Remove links or finish pending writes before importing.");
                        string name = Path.Combine(relative, entry.Name);
                        if (entry is DirectoryInfo)
                        {
                            pending.Push(name);
                            files.Add(name, -1);
                        }
                        else files.Add(name, ((FileInfo)entry).Length);
                    }
                }
                return files;
            }

            static void CopyVerified(string source, string stage, Dictionary<string, long> files)
            {
                foreach (var entry in files)
                {
                    string dest = Path.Combine(stage, entry.Key);
                    if (entry.Value < 0) Directory.CreateDirectory(dest);
                    else
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        string file = Path.Combine(source, entry.Key);
                        using (var input = File.OpenRead(file))
                        using (var output = new FileStream(dest, FileMode.CreateNew, FileAccess.Write))
                            input.CopyTo(output);
                        File.SetLastWriteTimeUtc(dest, File.GetLastWriteTimeUtc(file));
                    }
                }
                var current = Inventory(source);
                if (files.Count != current.Count || files.Any(pair => !current.ContainsKey(pair.Key) || current[pair.Key] != pair.Value))
                    throw new IOException("The source folder changed during import.");
                foreach (var pair in files.Where(p => p.Value >= 0))
                    if (Gt7Update173.FileHash(Path.Combine(source, pair.Key)) != Gt7Update173.FileHash(Path.Combine(stage, pair.Key)))
                        throw new IOException("The save copy failed verification.");
            }

            internal static bool NeedsTemplate(string from)
            {
                string folder = Path.Combine(Slot(from), "_sd", "gt7offline");
                CheckPath(folder);
                string file = Path.Combine(folder, "gt7save.bin");
                if (!File.Exists(file)) file = Path.Combine(folder, "gt7s173.bin");
                return !Gt7SaveLayout.Is173(file);
            }

            internal static int Import(string from, string root, string template = null)
            {
                string source = Slot(from), target = Slot(root);
                string parent = Path.GetDirectoryName(target);
                string suffix = Path.DirectorySeparatorChar.ToString();
                if ((source + suffix).StartsWith(target + suffix, StringComparison.OrdinalIgnoreCase) ||
                    (parent + suffix).StartsWith(source + suffix, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Select two separate Turismo7 installations."); // FIX-RT-315
                CheckDestination(root, target);
                if (!Directory.Exists(source)) throw new InvalidDataException("Select the Turismo7 folder containing user/savedata/CUSA24769."); // FIX-RT-315
                CheckPath(source);
                var files = Inventory(source);
                string sub = Path.Combine("_sd", "gt7offline");
                Func<string, string> key = name => Path.Combine(sub, name);
                bool legacy = files.ContainsKey(key("gt7s173.bin"));
                if ((legacy && (files.ContainsKey(key("gt7save.bin")) || files.ContainsKey(key("milestones.bin")))) ||
                    (!legacy && files.ContainsKey(key("milest_173.bin"))))
                    throw new InvalidDataException("The source mixes 1.71 and older 1.73 saves. Select a single version.");
                long size;
                if (!files.TryGetValue(key(legacy ? "gt7s173.bin" : "gt7save.bin"), out size) || size <= 0)
                    throw new InvalidDataException("Missing or empty GT7 progress file.");
                SaveKind kind = Inspect(source);
                if (kind == SaveKind.Old171)
                {
                    if (String.IsNullOrEmpty(template)) throw new InvalidDataException("Choose a fresh 1.73 save.");
                    CheckPath(Path.GetDirectoryName(Path.GetFullPath(template)));
                    if (!Gt7SaveLayout.Is173(template)) throw new InvalidDataException("Choose a valid 1.73 template.");
                }
                string id = Guid.NewGuid().ToString("N");
                string stage = Path.Combine(parent, "import-" + id), empty = Path.Combine(parent, "empty-" + id);
                Directory.CreateDirectory(stage);
                try
                {
                    CopyVerified(source, stage, files);
                    // Source stays untouched. Also make a local rollback point before conversion.
                    if (kind == SaveKind.Old171 || kind == SaveKind.Legacy173)
                        CopyBackup(stage, target, kind);
                    if (legacy)
                    {
                        string offline = Path.Combine(stage, sub);
                        File.Move(Path.Combine(offline, "gt7s173.bin"), Path.Combine(offline, "gt7save.bin"));
                        if (File.Exists(Path.Combine(offline, "milest_173.bin")))
                            File.Move(Path.Combine(offline, "milest_173.bin"), Path.Combine(offline, "milestones.bin"));
                    }
                    string progress = Path.Combine(stage, sub, "gt7save.bin");
                    var original = Gt7SaveLayout.Read(progress);
                    if (Gt7SaveLayout.NeedsTemplate(original))
                    {
                        if (String.IsNullOrEmpty(template))
                            throw new InvalidDataException("Select a separate 1.73 gt7save.bin to supply the new records.");
                        var result = Gt7SaveLayout.Upgrade(original, Gt7SaveLayout.Read(template));
                        File.WriteAllBytes(progress, result);
                        if (!Gt7SaveLayout.Read(progress).SequenceEqual(result))
                            throw new IOException("Converted save verification failed.");
                    }
                    if (Inspect(stage) != SaveKind.Current173)
                        throw new InvalidDataException("Could not verify the imported 1.73 save.");
                    CheckDestination(root, target);
                    Directory.Move(target, empty);
                    try
                    {
                        CheckEmpty(empty);
                        Directory.Move(stage, target);
                    }
                    catch
                    {
                        if (!Directory.Exists(target)) Directory.Move(empty, target);
                        throw;
                    }
                    try { RemoveEmpty(empty); }
                    catch (IOException) { }
                    catch (UnauthorizedAccessException) { }
                    return files.Count(pair => pair.Value >= 0);
                }
                finally { if (Directory.Exists(stage)) Directory.Delete(stage, true); }
            }

            static void RemoveEmpty(string dir)
            {
                CheckPath(dir);
                foreach (var child in Directory.GetDirectories(dir)) RemoveEmpty(child);
                Directory.Delete(dir, false);
            }
        }

        Button importGt7Save;
        async System.Threading.Tasks.Task ImportGt7Save()
        {
            if (busy || IsGameRunning()) return;
            try
            {
                using (var picker = new FolderBrowserDialog {
                    Description = "Select the source Turismo7 folder for a 1.71 or earlier 1.73 save. Close GT7 first.", // FIX-RT-315
                    ShowNewFolderButton = false })
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) return;
                    string template = null;
                    if (SaveImport173.NeedsTemplate(picker.SelectedPath))
                    {
                        using (var file = new OpenFileDialog {
                            Title = "Choose your own fresh 1.73 gt7save.bin from another installation",
                            Filter = "GT7 save|gt7save.bin;gt7s173.bin", CheckFileExists = true })
                        {
                            if (file.ShowDialog(this) != DialogResult.OK) return;
                            template = file.FileName;
                        }
                    }
                    string selected = picker.SelectedPath, dest = root;
                    string media;
                    busy = true;
                    try
                    {
                        RefreshState();
                        media = await System.Threading.Tasks.Task.Run(() => SaveImport173.Media(SaveImport173.Slot(selected), selected));
                    }
                    finally { busy = false; RefreshState(); }
                    string detail = template == null ? "Copy the existing 1.73 save using standard filenames." :
                        "Use the record IDs and four new records from:\n" + template +
                        "\nExisting record contents stay unchanged. The game may need to upgrade them.";
                    if (MessageBox.Show(this, "Copy user/savedata/CUSA24769 from\n" + picker.SelectedPath +
                        "\ninto this 1.73 installation?\n\n" + detail + "\n\n" + media +
                        "\n\nExperimental. Keep both originals and test Offline first.",
                        "Import GT7 save", MessageBoxButtons.YesNo, MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
                    if (busy || IsGameRunning()) throw new IOException("Close GT7 first.");
                    int count;
                    busy = true;
                    try
                    {
                        RefreshState();
                        SetStatus("Copying and verifying the GT7 save folder...");
                        count = await System.Threading.Tasks.Task.Run(() => SaveImport173.Import(selected, dest, template));
                    }
                    finally { busy = false; RefreshState(); }
                    MessageBox.Show(this, count + " file(s) copied and verified. Start Offline and check the garage and credits. " +
                        "Reopen the game to check progress before relying on the copy.", "Import GT7 save");
                }
            }
            catch (Exception e) { MessageBox.Show(this, e.Message, "Save import stopped", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        void RefreshStateGt7()
        {
            bool ready = File.Exists(Exe) && (RuntimeReadsGameFolders() ? GameFile("contents\\gt.idx") != null
                                                         : File.Exists(Path.Combine(App0Layout.Top(root, info.TitleId), "contents", "gt.idx")));
            bool running = IsGameRunning();
            play.Enabled = ready && !busy && !running;
            if (setup != null) setup.Enabled = !busy && !running;
            if (importGt7Save != null)
            {
                importGt7Save.Visible = RootReady(GameKind.GT7);
                importGt7Save.Enabled = !busy && !running;
            }
            if (addDlss != null) addDlss.Enabled = !busy && !running;
            if (downloadDlss != null) downloadDlss.Enabled = !busy && !running;
            // FEAT-RT-182: refresh the localized status when the game starts or exits.
            if (!busy) status.Text = Translate(ready ? "Ready to play" : "Open Installation to set up GT7.");
            if (running) status.Text = Translate("GT7 is running. Close the game before running Setup.");
        }


        static bool IsGameRunning()
        {
            var games = GameInfo.GT7.Running(); // FEAT-RT-082: either name
            bool running = games.Length > 0;
            foreach (var game in games) game.Dispose();
            return running;
        }


        /// Set up couldn't use a game or system module file: the dump needs doing again.
        void ShowRedumpHint(DumpFileException problem)
        {
            if (problem is NotDecryptedException) { ShowNotDecrypted((NotDecryptedException)problem); return; } // FIX-RT-029
            MessageBox.Show(this,
                "Set up couldn't use this file:\n" + problem.File + "\n\n" + problem.Message + "\n\n" +
                "Your game dump or system modules (sys_modules) look incomplete or damaged. " +
                "Dump the game and/or the system modules from your PS4 again, then run Set up again.",
                "Set up: redump needed", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }


        void RunSetupGt7()
        {
            if (IsGameRunning())
                throw new Exception("Close GT7 before running Set up.");
            MigrateGt7Serial(); // GAME-004
            string baseDir = settings.Game, updateDir = settings.Update;
            var layout = new GameLayout(baseDir, updateDir, root);
            settings.Save();
            Log("Gran Turismo 7 (" + layout.Edition + "), update " + (layout.Update ?? "unknown") + " (APP_VER " + layout.Version + ")");
            // FEAT-GT7-275, FIX-GT7-276: select the eboot profile by update. Online play is a launch setting.
            bool update173 = Gt7Update173.Candidate(layout.Update);
            if (!update173) SaveImport173.Guard(root, false);
            if (update173)
                MozaModule.Check(root);
            else if (layout.Update == null)
                Log("Warning: unknown GT7 version. Turismo7 can only run the standard 1.71 conversion without version metadata.");
            else if (layout.Update != GameLayout.RequiredUpdate && layout.Update != "1.71")
                throw new InvalidDataException("Turismo7 supports GT7 1.71 or 1.73, but the selected game is update " + layout.Update + ". Select a 1.71 or verified 1.73 dump.");
            foreach (string name in new[] { "libSceVideoOut.prx", "libSceMbus.prx", "libSceTextToSpeech.prx" })
                if (!File.Exists(Path.Combine(root, "libs", name)))
                    throw new Exception("The Turismo7 runtime is incomplete: libs\\" + name + " is missing. Extract the full release archive first.");

            string fontDir, font2Dir;
            FindFonts(settings.Fonts, out fontDir, out font2Dir);
            var firmware = new Dictionary<string, string>();
            foreach (var name in FirmwareModulesGt7)
            {
                var found = FindModule(settings.Modules, name);
                if (found == null) throw new DumpFileException(name + ".sprx", "System module " + name + " was not found under " + settings.Modules + ".");
                firmware[name] = found;
            }
            foreach (var name in OptionalFirmwareModules)
            {
                var found = FindModule(settings.Modules, name);
                if (found != null) firmware[name] = found;
                else Log("Note: " + name + " is not in the system modules folder; some related game features may be unavailable.");
            }

            // The bundled community Offline mode patch (only that group of the file is used).
            string offlinePath = OfflinePatchPath;
            OfflinePatch offline = null;
            OfflinePatch profile173 = null;
            string sourceHash = null, conversionHash = null;
            if (update173)
                profile173 = OfflinePatch.Load173(Path.Combine(root, "patches"));
            else if (File.Exists(offlinePath))
            {
                offline = OfflinePatch.Load(offlinePath);
                Log("Found the " + OfflinePatch.GroupName + " patch " + offline.Version + " (" + offline.Writes.Count + " lines) in patches\\" + GameLayout.TitleId + ".xml.");
            }

            // 1. The executable and modules to convert, unwrapped to plain ELF.
            SetStatus("Preparing the game files...");
            string work = info.OwnFolder(root, "convert"); // FEAT-GTS-291: convert\CUSA24769
            string workModules = Path.Combine(work, "sce_module");
            if (Directory.Exists(workModules)) Directory.Delete(workModules, true);
            Directory.CreateDirectory(workModules);
            if (update173)
            {
                byte[] prepared = Gt7Update173.Load(layout.Get("eboot.bin"), profile173, out sourceHash, Log, Path.Combine(root, "patches"));
                conversionHash = GameLayout.Sha256(prepared);
                File.WriteAllBytes(Path.Combine(work, "eboot.elf"), prepared);
            }
            else Unwrap(layout.Get("eboot.bin"), Path.Combine(work, "eboot.elf"), offline);
            foreach (var name in new[] { "libc.prx", "libSceFios2.prx" })
            {
                string source = layout.Get("sce_module\\" + name);
                if (source == null) throw new DumpFileException("sce_module\\" + name, "The game's sce_module\\" + name + " is missing.");
                Unwrap(source, Path.Combine(workModules, name), null, update173);
            }
            foreach (var name in new[] { "libSceSecure.prx", "logiWheel.prx" })
            {
                string source = layout.Get(name);
                if (source != null) Unwrap(source, Path.Combine(workModules, name), null, update173);
            }
            foreach (var pair in firmware) Unwrap(pair.Value, Path.Combine(workModules, pair.Key + ".prx"), null, update173);

            // 2. Convert.
            SetStatus("Converting the game for Windows (this takes a while)...");
            string converter = DistributionTools.Converter(root);
            if (!File.Exists(converter)) throw new Exception("The Turismo7 converter is missing from the installation.");
            string convertedRoot = Path.Combine(work, "runtime-" + Guid.NewGuid().ToString("N"));
            string convertedExe = Path.Combine(convertedRoot, "GT7.exe");
            // FEAT-GTS-291: the converted modules go in app0\CUSA24769 (App0Layout), and GT7.exe loads them from there.
            bool perGame = App0Layout.Supported(root);
            string app0Option;
            string app0Target = App0Layout.SetupFolder(root, info.TitleId, perGame, out app0Option);
            string convertedModules = Path.Combine(perGame ? App0Layout.Folder(convertedRoot, info.TitleId) : Path.Combine(convertedRoot, "app0"), "sce_module");
            if (!perGame) Log("Note: this folder's converter or runtime libraries predate app0\\" + info.TitleId + "; the converted modules go in app0 as before.");
            Directory.CreateDirectory(convertedModules);
            int code = Run(converter, "--windows --ps4 --skip-syscall-check --registry" + app0Option + " --report \"" +
                Path.Combine(work, "port-report.json") + "\" \"" + Path.Combine(work, "eboot.elf") + "\" \"" + convertedExe + "\"", work);
            if (code != 0) // FIX-RT-029: an input the converter couldn't read as an ELF is not a decrypted dump
            {
                var notDecrypted = NotDecryptedException.FromConverterLog(Path.Combine(work, "convert.log"), layout.Get("eboot.bin"));
                if (notDecrypted != null) throw notDecrypted;
            }
            if (code != 0 || !File.Exists(convertedExe)) throw new Exception("The converter failed (exit code " + code + "); the previous game executable was preserved. See convert\\" + info.TitleId + "\\convert.log.");
            if (offline != null)
            {
                int removed = offline.Apply(convertedExe, File.ReadAllBytes(Path.Combine(work, "eboot.elf")));
                // The patch writes its dealership catalog to /data/gt7offline (data\CUSA24769\gt7offline, FEAT-GTS-291).
                Directory.CreateDirectory(Path.Combine(info.OwnFolder(root, "data"), "gt7offline"));
                Log("Applied the " + OfflinePatch.GroupName + " patch to " + info.ExeName + (removed > 0 ? " (" + removed + " overlapping relocations disabled)." : "."));
            }
            if (update173)
            {
                Gt7Update173.VerifyOutput(File.ReadAllBytes(convertedExe), File.ReadAllBytes(Path.Combine(work, "eboot.elf")), profile173, conversionHash);
                Directory.CreateDirectory(Path.Combine(info.OwnFolder(root, "data"), "gt7offline"));
                Log("Verified the GT7 1.73 Offline mode patch on the converted executable.");
                Gt7Languages.Prepare(convertedExe,Convert.ToString(GameSetting(root,"General","system_language")),line=>Log(line));
            }
            GameExe.PrepareGt7(convertedExe, layout.Get("sce_sys\\icon0.png"));
            Log("Prepared " + info.ExeName + " with the game's icon.");
            string stamp173 = null;
            if (update173)
            {
                if (sourceHash != Gt7Update173.FileHash(layout.Get("eboot.bin")) ||
                    profile173.Identity() != OfflinePatch.Load173(Path.Combine(root, "patches")).Identity())
                    throw new InvalidDataException("GT7 1.73 input or profile changed during Set up. Try again.");
                stamp173 = Gt7Update173.State(sourceHash, profile173, convertedExe);
                PrepareSave173(root, false);
                SaveImport173.Guard(root, true, WarnUnknown173);
            }

            // 3. app0: only the converted modules. The game reads its own files from the update, then the
            //    base game folder (FEAT-GTS-251; see core/libs/prx/libc/include/AppOverlay.hpp).
            SetStatus("Linking the game files...");
            // The new GT7.exe loads app0\CUSA24769\sce_module: the folder's older app0 moves there first.
            if (update173 || Installed173()) File.WriteAllText(OfflineStampPath, update173 ? "setup-incomplete-173" : "setup-incomplete");
            if (perGame) foreach (string note in App0Layout.Migrate(root, info, true)) Log(note);
            if (RuntimeReadsGameFolders()) UseGt7GameFolders(layout, convertedModules, app0Target);
            else
            {
                Log("These runtime libraries need the game's files linked into app0.");
                LinkGameFiles(layout, convertedModules, app0Target);
            }
            File.Copy(convertedExe, Exe, true);
            string registry = Path.ChangeExtension(convertedExe, ".registry.json");
            if (File.Exists(registry)) File.Copy(registry, Path.ChangeExtension(Exe, ".registry.json"), true);
            // The converter's own GT7.exe (and those of earlier Set ups) stay as GT7.exe.converted: started
            // from convert\runtime-*, GT7 found none of the launcher's settings next to it.
            foreach (string runtimeDir in Directory.GetDirectories(work, "runtime-*"))
            {
                string leftover = Path.Combine(runtimeDir, "GT7.exe");
                if (!File.Exists(leftover)) continue;
                string kept = leftover + ".converted";
                if (File.Exists(kept)) File.Delete(kept);
                File.Move(leftover, kept);
            }

            // 4. Fonts.
            SetStatus("Copying the fonts...");
            CopyDirectory(fontDir, Path.Combine(root, "sys", "common", "font"));
            CopyDirectory(font2Dir, Path.Combine(root, "sys", "common", "font2"));

            // GT7's runtime settings and directories; no GT Sport scripts or shader packs.
            ConfigureGT7();
            UsePortableShaderCache();
            // Which Offline mode patch file GT7.exe was built with, so that Play notices a file added,
            // changed or removed later (adding it alone changes nothing until GT7.exe is rebuilt).
            // Record the group used for conversion, even if the XML changes during Set up.
            File.WriteAllText(OfflineStampPath, stamp173 ?? (offline == null ? "none" : "GT7-01.71|" + offline.Identity()));

            Log("Set up finished.");
        }


        bool Installed173() { return Gt7Update173.Installed(root); }

        string OfflinePatchPath { get { return Path.Combine(root, "patches", GameLayout.TitleId + ".xml"); } }

        string OfflineStampPath { get { return Path.Combine(GameInfo.GT7.OwnFolder(root, "convert"), "offline-patch.txt"); } }


        // Set up must run again when the Offline mode patch file differs from the one GT7.exe was built
        // with. A folder set up before this check has no record: it was built without the file unless
        // the dealership catalog folder exists.
        bool OfflinePatchChanged()
        {
            bool newer = Gt7Update173.Selected(settings.Game, settings.Update);
            if (!newer) SaveImport173.Guard(root, false);
            if (newer)
            {
                SetStatus("Checking GT7 1.73 files...");
                bool stale = !File.Exists(OfflineStampPath) ||
                    !Gt7Update173.Current(File.ReadAllText(OfflineStampPath).Trim(), settings.Game,
                        settings.Update, Path.Combine(root, "patches"), Exe);
                if (!stale)
                {
                    PrepareSave173(root, false);
                    SaveImport173.Guard(root, true, WarnUnknown173);
                }
                return stale;
            }
            if (File.Exists(OfflineStampPath))
                return !OfflinePatch.Current171(File.ReadAllText(OfflineStampPath).Trim(), OfflinePatchPath);
            bool applied = Directory.Exists(Path.Combine(GameInfo.GT7.OwnFolder(root, "data"), "gt7offline"));
            return File.Exists(OfflinePatchPath) != applied;
        }


        // FIX-RT-024: why a game file could not be linked. Hard links and symbolic links need NTFS (or
        // ReFS) on both sides; on an exFAT or FAT32 drive, often a removable one, both fail even with
        // RyGT on the game's drive and Developer Mode on, which the old message alone suggested
        // (rygt7 issue 36).
        static string LinkFailure(string source, string link, int error)
        {
            string text = "Could not link " + source + " (Windows error " + error + "). ";
            foreach (string path in new[] { source, link })
            {
                try
                {
                    var drive = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(path)));
                    string format = drive.DriveFormat;
                    if (!format.Equals("NTFS", StringComparison.OrdinalIgnoreCase) &&
                        !format.Equals("ReFS", StringComparison.OrdinalIgnoreCase))
                        return text + drive.Name + " is formatted " + format + ", and Windows can only link files on NTFS. " +
                               "Put the game files and Turismo7 on an NTFS drive (or convert this one to NTFS).";
                }
                catch { }
            }
            return text + "Keep Turismo7 on the game's drive or enable Windows Developer Mode.";
        }

        // With a runtime that can't read the game folders (see RuntimeReadsGameFolders), app0 is linked
        // as before.
        void LinkGameFiles(GameLayout layout, string convertedModules, string app0)
        {
            string stage = Path.Combine(root, "app0.setup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            var unixLinks = new Dictionary<string, string>();
            int linked = 0;
            foreach (var pair in layout.Files)
            {
                if ((Gt7Update173.Candidate(layout.Update) && pair.Key.Equals(MozaModule.Name, StringComparison.OrdinalIgnoreCase)) ||
                    pair.Key.Equals("eboot.bin", StringComparison.OrdinalIgnoreCase) ||
                    pair.Key.StartsWith("sce_module\\", StringComparison.OrdinalIgnoreCase)) continue;
                string target = Path.Combine(stage, pair.Key);
                Directory.CreateDirectory(Path.GetDirectoryName(target));
                if (Wine.Detected) unixLinks[target] = pair.Value;
                else if (!Native.CreateHardLink(target, pair.Value, IntPtr.Zero) &&
                         !Native.CreateSymbolicLink(target, pair.Value, 2))
                    throw new Exception(LinkFailure(pair.Value, target, Marshal.GetLastWin32Error()));
                linked++;
            }
            if (Wine.Detected) Wine.Link(unixLinks);
            foreach (var pair in layout.Files)
            {
                if ((Gt7Update173.Candidate(layout.Update) && pair.Key.Equals(MozaModule.Name, StringComparison.OrdinalIgnoreCase)) ||
                    pair.Key.Equals("eboot.bin", StringComparison.OrdinalIgnoreCase) ||
                    pair.Key.StartsWith("sce_module\\", StringComparison.OrdinalIgnoreCase)) continue;
                string problem = ReadProblem(Path.Combine(stage, pair.Key), new FileInfo(pair.Value).Length);
                if (problem != null) throw new Exception("Linked " + pair.Key + " " + problem + ".");
            }
            // The converter writes its modules under app0. Copy those small converted files,
            // never the source PRX files, into the new data tree before swapping directories.
            CopyDirectory(convertedModules, Path.Combine(stage, "sce_module"));
            if (Gt7Update173.Candidate(layout.Update)) MozaModule.Stage(root, stage);
            string previous = PreviousApp0(app0);
            if (Directory.Exists(app0)) Directory.Move(app0, previous);
            Directory.CreateDirectory(Path.GetDirectoryName(app0));
            try { Directory.Move(stage, app0); }
            catch { if (Directory.Exists(previous)) Directory.Move(previous, app0); throw; }
            Log("Linked " + linked + " game files. Update files override matching base files; other base files are preserved.");
        }


        /// FEAT-GT7-334: the Game page's Power Pack switch: the renderer's FEAT-GT7-462, off unless switched on. It is
        /// the Advanced page's entry (one value, shown in both places), so it is not one of SwitchWalker.LauncherManaged.
        internal const string PowerPackName = "SHADGT_GT7_POWER_PACK";

        /// As the game gets it: the last entry that is on counts, and the renderer takes a value that starts with 1.
        internal static bool PowerPackOn(IEnumerable<EnvVar> env, string name)
        {
            var entry = env.LastOrDefault(e => e.Enabled && e.Name == name);
            return entry != null && entry.Value.StartsWith("1", StringComparison.Ordinal);
        }

        void AddPowerPack(TableLayoutPanel page)
        {
            var section = Section(page, "Power Pack");
            var row = Gt7Switch("Game", PowerPackName, "Open the Power Pack (if you own it)", PowerPackOn, null);
            row.Enabled = RootReady(GameKind.GT7);
            section.Controls.Add(row);
            section.Controls.Add(Hint("Shows the Power Pack's ship on the world map from the start; without this GT7 waits for Menu Book 9. " +
                                      "The game can't ask the PlayStation Store here whether you own the pack, so switch this on only if you do. " +
                                      "Game updates 1.71 and 1.73. Applies at the next game start."));
        }


        /// Whether the installed renderer (libs\libSceVideoOut.prx) names this switch, so reads it (FEAT-GT7-181):
        /// an option for a switch an older renderer does not have would do nothing.
        bool RendererReads(string name)
        {
            try { return NamesSwitch(File.ReadAllBytes(Path.Combine(root, SwitchWalker.RendererFile)), name); }
            catch { return false; }
        }


        /// Whether these bytes hold the switch's name as a whole NUL-terminated string: not the start of a longer
        /// name, nor the end of one (as SwitchWalker reads names).
        internal static bool NamesSwitch(byte[] data, string name)
        {
            byte[] text = Encoding.ASCII.GetBytes(name);
            for (int i = 0; i + text.Length < data.Length; i++)
            {
                if (data[i] != text[0]) continue;
                int j = 1;
                while (j < text.Length && data[i + j] == text[j]) j++;
                if (j != text.Length || data[i + j] != 0) continue;
                byte before = i > 0 ? data[i - 1] : (byte)0;
                bool nameByte = before == '_' || (before >= '0' && before <= '9') || (before >= 'A' && before <= 'Z') ||
                                (before >= 'a' && before <= 'z');
                if (!nameByte) return true;
            }
            return false;
        }


        /// FEAT-GT7-181: the renderer's variables for a GPU.dlss_texture_detail value. Full (and anything unknown,
        /// as the page shows it) sets nothing: they are the renderer's defaults, and a script's own values stay.
        internal static void DlssDetailVariables(string setting, out string bias, out string extra)
        {
            bias = setting == "off" ? "0" : setting == "reduced" ? "1" : null;
            extra = setting == "reduced" ? "0" : null;
        }


        /// Whether the installed runtime reads /app0 from the game folders itself (FEAT-GTS-251): its
        /// libc exports ListLayeredDirectory. Release packages can pair a new launcher with older
        /// runtime libraries, which only find the game's files when they are linked into app0.
        bool RuntimeReadsGameFolders()
        {
            try
            {
                byte[] data = File.ReadAllBytes(Path.Combine(root, "libs", "libc.prx"));
                byte[] name = Encoding.ASCII.GetBytes("ListLayeredDirectory_nid_no_patch");
                for (int i = 0; i + name.Length <= data.Length; i++)
                {
                    if (data[i] != name[0]) continue;
                    int j = 1;
                    while (j < name.Length && data[i + j] == name[j]) j++;
                    if (j == name.Length) return true;
                }
            }
            catch { }
            return false;
        }


        // FEAT-GTS-251: the game reads /app0 straight from the update and base game folders (CUSA24769.RyGT.ini
        // game= and update=), so nothing is linked into app0 any more: before, every game file was
        // hard-linked there, which Explorer counted as another copy of the game, once more for each
        // app0.previous-* folder an earlier Set up left. Those links are removed too.
        void UseGt7GameFolders(GameLayout layout, string convertedModules, string app0)
        {
            string stage = Path.Combine(root, "app0.setup-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            // The converter writes its modules under app0. Copy those small converted files,
            // never the source PRX files, into the new app0 before swapping directories.
            CopyDirectory(convertedModules, Path.Combine(stage, "sce_module"));
            if (Gt7Update173.Candidate(layout.Update)) MozaModule.Stage(root, stage);
            string previous = PreviousApp0(app0);
            if (Directory.Exists(app0)) Directory.Move(app0, previous);
            Directory.CreateDirectory(Path.GetDirectoryName(app0));
            try { Directory.Move(stage, app0); }
            catch { if (Directory.Exists(previous)) Directory.Move(previous, app0); throw; }
            // app0.previous-* (app0 before FEAT-GTS-291) and app0.<serial>.previous-* (app0\<serial>).
            foreach (string old in Directory.GetDirectories(root, "app0*.previous-*"))
                RemoveGt7GameLinks(old, layout, Log);
            Log("The game reads its files from " + (settings.Update.Length > 0 ? settings.Update + " and " : "") + settings.Game +
                "; update files override matching base files.");
        }


        /// Where the app0 Set up replaces is kept: beside app0 in the runtime folder, never inside app0 (where a
        /// name that is not a serial would count as the layout before FEAT-GTS-291): app0.previous-<time> for
        /// app0, app0.<serial>.previous-<time> for app0\<serial>.
        string PreviousApp0(string app0)
        {
            string stamp = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff");
            string name = string.Equals(Path.GetFullPath(app0).TrimEnd('\\'), Path.GetFullPath(Path.Combine(root, "app0")).TrimEnd('\\'),
                                        StringComparison.OrdinalIgnoreCase) ? "app0" : "app0." + Path.GetFileName(app0);
            return Path.Combine(root, name + ".previous-" + stamp);
        }


        /// Removes from `folder` (an app0 an earlier Set up made) the links to the game's files: a file
        /// only when it is a link or the very same file on disk as the game's, a folder only when it is
        /// a junction or link. Folders left empty go, and so does `folder` itself when only that Set
        /// up's own converted modules are left. Copies and anything else are kept.
        internal static void RemoveGt7GameLinks(string folder, GameLayout layout, Action<string> Log)
        {
            int removed = 0, kept = 0;
            foreach (var pair in layout.Files)
            {
                string old = Path.Combine(folder, pair.Key);
                if (!File.Exists(old)) continue;
                try
                {
                    if ((File.GetAttributes(old) & FileAttributes.ReparsePoint) != 0 || SameFile(old, pair.Value)) { File.Delete(old); removed++; }
                    else kept++;
                }
                catch (Exception e) { kept++; Log("Note: could not remove the old link " + old + " (" + e.Message.TrimEnd('.') + ")."); }
            }
            foreach (string dir in Directory.GetDirectories(folder, "*", SearchOption.AllDirectories).OrderByDescending(d => d.Length))
            {
                try
                {
                    if (!Directory.Exists(dir)) continue;
                    // Deleting a junction or folder link removes the link, never what it points to.
                    if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) { Directory.Delete(dir, false); removed++; }
                    else if (!Directory.EnumerateFileSystemEntries(dir).Any()) Directory.Delete(dir, false);
                }
                catch { }
            }
            bool onlyModules = Directory.EnumerateFileSystemEntries(folder)
                .All(entry => Path.GetFileName(entry).Equals("sce_module", StringComparison.OrdinalIgnoreCase));
            if (onlyModules)
            {
                try { Directory.Delete(folder, true); }
                catch (Exception e) { Log("Note: could not remove " + folder + " (" + e.Message.TrimEnd('.') + ")."); }
            }
            if (removed > 0) Log("Removed " + removed + " links to the game's files from " + Path.GetFileName(folder) + ".");
            if (kept > 0) Log("Note: " + Path.GetFileName(folder) + " still has " + kept + " of the game's files that are not links to them; they were left alone.");
        }


        void ConfigureGT7()
        {
            WriteSetting("GPU", "native_renderer", true);
            WriteSetting("GPU", "readbacks_mode", 2);
            if (!LoadConfig().ContainsKey("General")) WriteSetting("General", "show_splash", true);
            // Photos: where the game's gallery Export writes pictures (FEAT-GT7-161), made now so
            // players find it in the ryGT7 folder.
            // GAME-005: GT7's saves are in user/savedata/CUSA24769 (the runtime moves a folder's old _sd and
            // download0 there at the first start; folders made here first, still empty, don't stop that).
            string saves = "user/savedata/" + GameInfo.GT7.TitleId + "/";
            foreach (string folder in new[] { saves + "_sd/local-data", saves + "_sd/sce_sdmemory", saves + "download0/APP_DATA", "temp", "temp0/" + GameInfo.GT7.TitleId, "logs", "patches", "shaders", "Photos" })
                Directory.CreateDirectory(Path.Combine(root, folder));
            for (int i = 1000; i < 1004; i++)
                foreach (string folder in new[] { "savedata", "trophy", "inputs" })
                    Directory.CreateDirectory(Path.Combine(root, "user", "home", i.ToString(), folder));
        }


        static Dictionary<string,object> FirstGraphics(bool light)
        {
            var v=new Dictionary<string,object>{{"GPU.t7_profile",0},{"GPU.t7_af",0},{"GPU.t7_wide",4},
                {"GPU.t7_highlights",0},{"GPU.t7_detail",false},{"GPU.t7_sharp",0}};
            if(!light)return v;
            foreach(string key in new[]{"ps4_pro_checkerboard","fsr_enabled","dlss_enabled","framegen_enabled","dlssg_enabled","full_screen"})
                v["GPU."+key]=false;
            v["GPU.ps4_pro_mode"]="off";
            v["GPU.window_width"]=1280; v["GPU.window_height"]=720;
            v["GPU.screen_aspect"]="16:9"; v["GPU.native_resolution"]="1280x720";
            v["GPU.shadow_map_size"]="1024"; v["GPU.shadow_range"]="1";
            v["GPU.texture_lod_bias"]="0"; v["GPU.wet_mirror_smooth"]="0.5";
            v["GPU.cube_pixels"]="128"; v["GPU.t7_af"]=2;
            return v;
        }

        void EnsureGT7Defaults()
        {
            var first=ReadGpuSettings(root,GameInfo.GT7);
            if(first.Count==0) {
                bool light=NeedsLightDefaults(PreviewAdapter(root),Environment.ProcessorCount);
                var cfg=LoadConfig();
                PortableProfile.Merge(cfg,FirstGraphics(light));
                if(!light)PortableProfile.Merge(cfg,PreviewValues(0,k=>PortableProfile.Get(cfg,"GPU."+k),root));
                PortableProfile.Merge(cfg,new Dictionary<string,object>{{"GPU.t7plus_profile",2}});
                PlusSync((Dictionary<string,object>)cfg["GPU"]);
                Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
                PortableProfile.Write(ConfigPath,PortableProfile.Json(cfg));
            }
            DefaultSetting("GPU", "native_renderer", true);
            DefaultSetting("GPU", "readbacks_mode", 2);
            DefaultSetting("GPU", "compile_mode", 2);
            DefaultSetting("GPU", "precompile_shaders", false);
            DefaultSetting("General", "show_splash", true);
            DefaultSetting("General", "player_names", "Player 1,Player 2");
            DefaultSetting("Input", "background_controller_input", true);
        }


        void DefaultSetting(string section, string key, object value)
        {
            var config = LoadConfig();
            object stored;
            var values = config.TryGetValue(section, out stored) ? stored as Dictionary<string, object> : null;
            if (values == null || !values.ContainsKey(key)) WriteSetting(section, key, value);
        }


        void PlayGt7()
        {
            if (IsGameRunning()) { RefreshState(); return; }
            MigrateGt7Serial(); // GAME-004
            if (!File.Exists(Exe)) { MessageBox.Show(this, "Press Set up first."); return; }
            try { ResolveVulkanDevice(); }
            catch (Exception e) { MessageBox.Show(this, e.Message); return; }
            // Without its data index GT7 closes right after the splash screen.
            string dataIndex = RuntimeReadsGameFolders() ? GameFile("contents\\gt.idx") : null;
            string linkedIndex = Path.Combine(App0Layout.Top(root, info.TitleId), "contents", "gt.idx");
            if (dataIndex == null && File.Exists(linkedIndex)) dataIndex = linkedIndex;
            string dataProblem = dataIndex == null ? "is missing" : ReadProblem(dataIndex, -1);
            if (dataProblem != null)
            {
                MessageBox.Show(this, "GT7's data index contents\\gt.idx " + dataProblem + ", so the game can't start.\n\n" +
                                "Check that the game and update folders in the settings still exist, then press Set up again.");
                return;
            }
            if (!ConfirmPageFile()) return; // FEAT-RT-080
            // FEAT-RT-365: override only this invocation. Never persist a fallback.
            bool monitorOnce=false;
            var xrProbe=new ProcessStartInfo();
            CustomEnvironment.Apply(xrProbe,new Settings(GameInfo.GT7.IniPath(root)).Env);
            if((xrProbe.EnvironmentVariables["SHADGT_VR"]??"").StartsWith("1") && !RuntimeRegistered(xrProbe)){
                var answer=MessageBox.Show(this,GraphicsLabel(
                    "OpenXR could not be verified. Use the monitor for this session? Choose No to try experimental VR or Cancel to go back.",
                    "Não foi possível verificar o OpenXR. Usar o monitor nesta sessão? Escolha Não para tentar o VR experimental ou Cancelar para voltar.",
                    "No se pudo verificar OpenXR. ¿Usar el monitor en esta sesión? Elige No para probar la RV experimental o Cancelar para volver."),
                    "Turismo7 · VR",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button3);
                if(answer==DialogResult.Cancel)return;
                monitorOnce=answer==DialogResult.Yes;
            }
            // The one-time steps below can take minutes (copying shaders, preparing them), so they run
            // beside the window, which keeps showing their progress.
            busy = true;
            RefreshState();
            var thread = new Thread(delegate ()
            {
                bool prepared = false;
                DumpFileException playDumpProblem = null;
                string saveProblem = null;
                bool cancelled = false;
                try
                {
                    string snapshot = SaveImport173.BackupBeforePlay(root);
                    if (snapshot != null) Log("Turismo7 backup OK: " + snapshot);
                    if(snapshot!=null && ReadSetting("General","t7_archive",false)) {
                        try { Log("Turismo7 archive: "+SaveImport173.ArchiveOlder(SaveImport173.Slot(root),BackupLimit(ReadIntSetting("General","t7_keep_backups",10)))); }
                        catch(Exception ex){ Log("Turismo7 archive: "+ex.Message); }
                    }
                    if (OfflinePatchChanged())
                    {
                        // patches\CUSA24769.xml was added, changed or removed after Set up: GT7.exe is
                        // rebuilt with it first (the dealerships said "Failed to get sales list" otherwise).
                        SetStatus("GT7 files changed. Running Set up again...");
                        Log("The GT7 dump, update or offline profile changed, or Set up has not finished. Running Set up again.");
                        setupLogPath = LogFiles.Prepare(root, "setup.log", info.TitleId);
                        RunSetupGt7();
                    }
                    if (Installed173())
                        MozaModule.Stage(root, App0Layout.Top(root, GameInfo.GT7.TitleId));
                    if (OldShaderCacheExists()) SetStatus("Moving your shaders to the shaders folder (once)...");
                    UsePortableShaderCache();
                    ConfigureGT7();
                    settings.Save();
                    prepared = true;
                }
                catch (OperationCanceledException e) { cancelled = true; Log(e.Message); }
                catch (InvalidDataException e) { saveProblem = e.Message; Log("ERROR: " + e.Message); }
                catch (DumpFileException e) { Log("ERROR: " + e.Message); playDumpProblem = e; }
                catch (Exception e) { Log("ERROR: " + e.Message); }
                PostIfAlive(this, new Action(delegate
                {
                    busy = false;
                    RefreshState();
                    if (cancelled) { status.Text = "Cancelled. Save unchanged."; return; }
                    if (saveProblem != null) MessageBox.Show(this, saveProblem, "GT7 preparation stopped");
                    if (playDumpProblem != null) ShowRedumpHint(playDumpProblem);
                    if (prepared)
                    {
                        StartGameGt7(root, ReportStartFailure,monitorOnce);
                        status.Text = "GT7 is starting. Logs: logs\\stdout.log and logs\\stderr.log.";
                    }
                    else status.Text = "Could not prepare GT7. See the log.";
                }));
            });
            thread.IsBackground = true;
            thread.Start();
        }


        /// Starts GT7.exe once, with session log rotation; after a GPU device loss it is not started
        /// again (FIX-GTS-491), the setup log says so.
        void StartGameGt7(string root, Action<string> failed,bool monitorOnce=false)
        {
            string exe = GameInfo.GT7.ExePath(root); // FEAT-RT-082
            // Folders set up by an earlier launcher get the icon and the Windows subsystem now.
            try { if (!GameExe.IsPrepared(exe)) GameExe.PrepareGt7(exe); } catch { }
            ThreadPool.QueueUserWorkItem(delegate
            {
                // DIAG-RT-204: correlate this launch with the saved preferences.
                var audit=new FoundationLog(root,"game","launch");
                string logDirectory;
                try
                {
                    logDirectory = LogFiles.PrepareRuntimeLogs(root, GameInfo.Of(GameKind.GT7).TitleId);
                }
                catch (Exception e)
                {
                    audit.Failure(e);
                    AppendSetupLog(root, GameInfo.GT7.TitleId, "Could not prepare game logs: " + e.Message);
                    failed("Could not prepare game logs: " + e.Message);
                    return;
                }

                Process started;
                int hudMode=ReadIntSetting("GPU","t7_hud",2);
                bool extraSensors=hudMode==3 && HudKeys.Skip(13).Any(k=>ReadSetting("GPU","t7_show_"+k,true));
                bool watchCpu=ReadSetting("General","show_fps_counter",false) && (hudMode==2 || (hudMode==3 && (extraSensors || ReadSetting("GPU","t7_show_cputemp",true))));
                bool backupOnExit = ReadSetting("General","t7_backup_exit",false);
                string session=null, sessionOptions=null, raceDevice="", reportLanguage=LauncherText.Normalize(state.Language);
                try
                {
                    var start = new ProcessStartInfo(exe)
                    { WorkingDirectory = root, UseShellExecute = false };
                    start.EnvironmentVariables["RYGT_LOG_DIRECTORY"] = logDirectory;
                    Wheel.NameSimucube(start); // FIX-RT-169
                    // GAME-004: the renderer and the runtime take the game from the launcher.
                    start.EnvironmentVariables["SHADGT_GAME"] = "gt7";
                    // FIX-RT-012: patches\scripts holds GT Sport's replacement scripts (GTS-005: GALLERY.ADC,
                    // UI_KIT.ADC...) in a folder both games share; the renderer would serve them to GT7 too.
                    start.EnvironmentVariables["SHADGT_SCRIPTS"] = "0";
                    start.EnvironmentVariables["RYTY_INTEROP_BASE"] = "8000000000";
                    // PERF-161: GT7's per-frame memory (0x200000000-0x208000000), which the CPU rewrites
                    // every frame and a few compute passes write too, stays in guest memory: kept in a
                    // renderer region, each CPU write faulted (about 60,000 a second) and was copied in.
                    // FIX-RT-002: GT7's GPU culling memory as one range (0x1020000000-0x1020412000),
                    // gap included: PS4 Pro mode moves visibility data into the gap the base PS4's
                    // three ranges left out. Keep in step with core/libs/prx/libc/src/LaunchDefaults.cpp.
                    start.EnvironmentVariables["RYGT_NATIVE_INPLACE_RANGES"] = "1020000000+412000,200000000+8000000";
                    // FIX-213: GT7 reads back what the GPU writes into its CPU pools from 0xe000000000
                    // up (GT Sport's are above 0xf000000000, the renderer's default); kept in a
                    // renderer region, the CPU saw stale data and culled the whole rear-view mirror.
                    start.EnvironmentVariables["RYGT_NATIVE_INPLACE_FROM"] = "e000000000";
                    SetRaceFrameRate(start.EnvironmentVariables, OfferedRaceFrameRate(GpuSetting(root, "race_fps_lock")));
                    // Shader cache size from the Graphics page. (FIX-RT-037: the AMD graphics fix is no
                    // longer set from the old setting; the switch stays on the Advanced page for tests.)
                    start.EnvironmentVariables["RYGT_DRIVER_CACHE_MAX_MB"] = DriverCacheMaxMb(root).ToString();
                    // FIX-GT7-269
                    if (!start.EnvironmentVariables.ContainsKey("SHADGT_DLSSG_FRAMES"))
                        start.EnvironmentVariables["SHADGT_DLSSG_FRAMES"] = DlssgFrames(root).ToString();
                    if (!start.EnvironmentVariables.ContainsKey("SHADGT_UPSCALE_QUALITY"))
                        start.EnvironmentVariables["SHADGT_UPSCALE_QUALITY"] = GpuSetting(root, "upscale_quality") as string ?? "auto";
                    // FEAT-RT-318: keep both Turismo7 texture bias aliases in sync with Picture settings.
                    // ConfigureDisplayLaunch applies Picture from the same GPU snapshot.
                    // FEAT-RT-032: the game language from the Display page (a PS4 language id). Never
                    // chosen: nothing is set, so an RTY_SYSTEM_LANGUAGE set by hand still applies.
                    GameLocale(start,GameSetting(root,"General","system_language"));
                    AppendSetupLog(root,GameInfo.GT7.TitleId,"GT7 system_language="+start.EnvironmentVariables["RYGT_SYSTEM_LANGUAGE"]);
                    start.EnvironmentVariables["TURISMO7_HUD"]=ReadIntSetting("GPU","t7_hud",2).ToString();
                    start.EnvironmentVariables["TURISMO7_HUD_RACE"]=ReadIntSetting("GPU","t7_hud_race",0).ToString();
                    start.EnvironmentVariables["TURISMO7_HUD_SCALE"]=ReadIntSetting("GPU","t7_hud_scale",1).ToString();
                    start.EnvironmentVariables["TURISMO7_HUD_FIELDS"]=string.Concat(HudKeys.Select(k=>ReadSetting("GPU","t7_show_"+k,true)?"1":"0"));
                    start.EnvironmentVariables["TURISMO7_HUD_OPACITY"]=ReadIntSetting("GPU","t7_hud_opacity",4).ToString();
                    start.EnvironmentVariables["TURISMO7_HUD_POSITION"]=ReadIntSetting("GPU","t7_hud_position",0).ToString();
                    var vulkanMode=CurrentVulkanMode();
                    bool parallelRequested=ReadIntSetting("GPU","t7_recorders",1)==3;
                    ApplyExperimentalGraphics(start,parallelRequested?PreviewAdapter(root):null,parallelRequested,
                        vulkanMode==VulkanMode.Compatibility);
                    // FEAT-GT7-181: DLSS texture detail from the Graphics page. Reduced: the bias without its -1;
                    // Off: no bias; Full sets nothing. A renderer without these switches ignores them.
                    string dlssBias, dlssExtra;
                    DlssDetailVariables(GpuSetting(root, "dlss_texture_detail") as string, out dlssBias, out dlssExtra);
                    if (dlssBias != null) start.EnvironmentVariables["RYGT_DLSS_TEMPORAL_MIP_BIAS"] = dlssBias;
                    if (dlssExtra != null) start.EnvironmentVariables["RYGT_DLSS_TEMPORAL_MIP_EXTRA"] = dlssExtra;
                    // FEAT-GTS-254: the Advanced page's switches and other variables last, so they win.
                    TrophyStore.ApplyEnvironment(root, start);
                    var customEnv = new Settings(GameInfo.GT7.IniPath(root)).Env;
                    if(monitorOnce)SetHeadset(customEnv,false);
                    ConfigureDisplayLaunch(start, root, GameInfo.GT7, customEnv);
                    ConfigurePreparation(start, GpuSetting(root, "t7_shader_mode"));
                    if (start.EnvironmentVariables["TURISMO7_SHADER_MODE"] == "menu") {
                        Directory.CreateDirectory(Path.Combine(root, "shaders"));
                        File.Delete(Path.Combine(root, "shaders", "T7-menu.run"));
                        File.Delete(Path.Combine(root, "shaders", "T7-prewarm.txt"));
                    }
                    AppendSetupLog(root, GameInfo.GT7.TitleId, "T7-SHADER mode=" + start.EnvironmentVariables["TURISMO7_SHADER_MODE"] +
                        " prewarm=" + start.EnvironmentVariables["SHADGT_PREWARM"]);
                    string shaderLanguage=LauncherText.Normalize(state.Language);
                    start.EnvironmentVariables["TURISMO7_LANGUAGE"] = shaderLanguage;
                    AppendSetupLog(root,GameInfo.GT7.TitleId,"T7-SHADER language="+shaderLanguage);
                    ApplyEyeScale(start,ReadIntSetting("GPU","t7_vr_scale",0));
                    MonitorOptions(start,ReadIntSetting("GPU","t7_monitor_mirror",0),ReadIntSetting("GPU","t7_spray",0));
                    ApplySubmission(start,ReadIntSetting("GPU","t7_submit",0),vulkanMode==VulkanMode.Standard);
                    ApplyCompatibility(start,ReadIntSetting("GPU","t7_vr_mirror",0),ReadIntSetting("GPU","t7_particles",0),vulkanMode==VulkanMode.Maximum);
                    ConfigureWeightUnit(start, root); // FEAT-GT7-998
                    // FIX-RT-063: each one by name and value, so a bug report's setup.log shows them.
                    string customLine = CustomEnvironment.Describe(customEnv);
                    if (customLine != null) AppendSetupLog(root, GameInfo.GT7.TitleId, customLine);
                    RigPrograms.Starting(root, customEnv, line => AppendSetupLog(root, GameInfo.GT7.TitleId, line)); // FEAT-GT7-793
                    // FIX-RT-084: not as the launcher's child, so Discord finds the game.
                    try {
                        string folder=Path.Combine(root,"launcher","Benchmark");
                        Directory.CreateDirectory(folder);
                        session=Path.Combine(folder,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".csv");
                        sessionOptions="Turismo7 "+LauncherVersion.Semantic+"  /  "+"Graphics+ "+PlusName(ReadIntSetting("GPU","t7plus_profile",0))+"  /  "+ReadStringSetting("GPU","native_resolution","auto")+Environment.NewLine+string.Join(Environment.NewLine,start.EnvironmentVariables.Keys.Cast<string>()
                            .Where(k=>new[]{"SHADGT_RECORDERS","SHADGT_ASYNC_COMPUTE","SHADGT_VR_PARTICLE_QUEUE","SHADGT_FEED_GPU_MIN","SHADGT_NATIVE_PREPARE_WORKERS","SHADGT_PRECOMPILE_KEEP","TURISMO7_AA_MODE","TURISMO7_FILTER","SHADGT_TEXTURE_LOD_BIAS","TURISMO7_GRAPHICS","TURISMO7_FIDELITY","TURISMO7_SHARP","SHADGT_GT7_SHADOW_MAP_SIZE","SHADGT_GT7_SHADOW_RANGE","SHADGT_GT7_NO_SPECTATORS","SHADGT_GT7_WET_MIRROR_SMOOTH","SHADGT_GT7_WET_MIRROR_STEPS","SHADGT_GT7_CUBE_PIXELS","SHADGT_ANISOTROPY","SHADGT_IMAGE_RECYCLE_MB","TURISMO7_SHADER_MODE","TURISMO7_SDR_HIGHLIGHTS","TURISMO7_SDR_TONE"}.Contains(k))
                            .OrderBy(k=>k).Select(k=>k+" = "+start.EnvironmentVariables[k]));
                        if(!(start.EnvironmentVariables["SHADGT_VR"]??"").StartsWith("1")){
                            var settings=ReadGpuSettings(root,GameInfo.GT7);
                            raceDevice=RaceDevice(PreviewAdapter(root),OutputSize(k=>settings.ContainsKey(k)?settings[k]:null));
                        }
                        start.EnvironmentVariables["TURISMO7_FRAME_REPORT"]=session;
                    } catch(Exception ex) { session=null; audit.Record("benchmark="+ex.Message); }
                    audit.Launch(start);
                    started = DetachedStart.Start(start, line => AppendSetupLog(root, GameInfo.GT7.TitleId, line));
                }
                catch (Exception e)
                {
                    audit.Failure(e);
                    AppendSetupLog(root, GameInfo.GT7.TitleId, "Could not start GT7: " + e.Message);
                    failed(e.Message);
                    RigPrograms.Ended(line => AppendSetupLog(root, GameInfo.GT7.TitleId, line)); // FEAT-GT7-793
                    return;
                }
                if (started == null) { audit.Record("result=no_process_handle"); RigPrograms.Ended(line => AppendSetupLog(root, GameInfo.GT7.TitleId, line)); return; }
                audit.Record("stage=started");
                GameStarted(); // FIX-RT-075: GameEnded below ends the count
                bool lost=false;
                int exitCode = -1; // FIX-RT-075: GameEnded always runs, so the count never stays up
                try { using (Process game = started) { long ram=0;
                    if(watchCpu)CpuThermals.Start(game.Id,extraSensors);
                    while(!game.WaitForExit(1500)) {
                        try { game.Refresh(); ram=Math.Max(ram,game.PeakWorkingSet64); } catch {}
                    }
                    exitCode = game.ExitCode;
                    lost=RendererReportedDeviceLoss(logDirectory);
                    if (!lost && exitCode == 0 && backupOnExit) {
                        try { audit.Record("backup_exit=" + (SaveImport173.BackupBeforePlay(root)!=null?"verified":"empty")); }
                        catch(Exception ex) { audit.Record("backup_exit="+ex.Message); Log("GT7 backup: "+ex.Message); }
                    }
                    try { if(session!=null) WriteBenchmark(session,ram,exitCode,sessionOptions,reportLanguage,raceDevice); }
                    catch(Exception ex){ audit.Record("benchmark="+ex.Message); } } }
                catch (Exception e) { AppendSetupLog(root, GameInfo.GT7.TitleId, "Could not wait for GT7: " + e.Message); }
                RigPrograms.Ended(line => AppendSetupLog(root, GameInfo.GT7.TitleId, line)); // FEAT-GT7-793

                // FIX-GTS-491: after a GPU device loss the game is not started again. The interrupted
                // session could not be resumed anyway, and the restart hid the crash from the player
                // and ran a second session under the first one's launch (tests mixed the two).
                if(exitCode==-1) lost=RendererReportedDeviceLoss(logDirectory);
                if(lost || exitCode!=0) {
                    try {
                        var gpu=PreviewAdapter(root);
                        var dir=Path.Combine(root,"launcher","Diagnostics");
                        Directory.CreateDirectory(dir);
                        var report=Path.Combine(dir,"GT7-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff")+".txt");
                        File.WriteAllLines(report,new[]{"GT7 UTC "+DateTime.UtcNow.ToString("o"),
                            lost?"Vulkan device lost":"Abnormal exit · cause unknown","Exit "+exitCode,
                            gpu==null?"GPU ?":gpu.Name+" · "+(gpu.LocalBytes>>20)+" MiB",
                            Path.GetFileName(session),sessionOptions},Encoding.UTF8);
                        audit.Record("diagnostics="+report);
                    } catch(Exception ex){audit.Record("diagnostics="+ex.Message);}
                }
                if (lost)
                    AppendSetupLog(root, GameInfo.GT7.TitleId, "Vulkan lost the GPU device (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "); GT7 was closed and is not started again. Its log: " + Path.Combine(logDirectory, "stdout.log") + ", renamed stdout-<UTC time>.log at the next start (the first one after this time).");
                audit.Finished(logDirectory,exitCode);
                // FEAT-RT-206. Keep evidence separate from the pending settings.
                try {
                    if (IsHandleCreated) BeginInvoke(new Action(delegate {
                        if (IsDisposed || this.root != root || target != GameKind.GT7) return;
                        lastBias = audit.ObservedBias;
                        if(lost && compatibilityMode!=null && !compatibilityMode.IsDisposed && CurrentVulkanMode()!=VulkanMode.Maximum) {
                            string prompt=GraphicsLabel("Vulkan lost the GPU. Enable Maximum compatibility in Graphics for future launches?",
                                "O Vulkan perdeu a conexão com a GPU. Ativar Compatibilidade máxima em Gráficos nas próximas inicializações?",
                                "Vulkan perdió la GPU. ¿Activar Compatibilidad máxima en Gráficos para próximos inicios?");
                            if(MessageBox.Show(this,prompt,"Turismo7",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                                compatibilityMode.SelectedIndex=(int)VulkanMode.Maximum;
                        }
                        try { RefreshQuality(LoadConfig()); }
                        catch (Exception ex) { audit.Failure(ex); }
                    }));
                } catch (InvalidOperationException) { }
                GameEnded(root, GameInfo.GT7, exitCode); // FIX-RT-073, FIX-RT-074
            });
        }
    }
}

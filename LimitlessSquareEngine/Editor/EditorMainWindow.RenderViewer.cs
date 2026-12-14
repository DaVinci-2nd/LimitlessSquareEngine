using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using LimitlessSquareEngine.Engine;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace LimitlessSquareEngine.Editor
{
    public sealed partial class EditorMainWindow
    {
        private const int RenderViewerDefaultHeight = 280;
        private const double RenderViewerMinPixelSize = 64.0;
        private const double RenderViewerMaxPixelSize = 512.0;
        private const double RenderViewerRotateSensitivity = 0.5;
        private const double RenderViewerAutoRotateDegreesPerSecond = 30.0;
        private const double RenderViewerPlaybackMinRequestIntervalSeconds = 1.0 / 30.0;
        private const double RenderViewerMtimePollIntervalSeconds = 0.5;
        private const int RenderViewerWaveformPointCount = 256;

        private Grid? _renderViewerCanvas;
        private ScrollViewer? _renderViewerImageScroller;
        private Image? _renderViewerImage;
        private TextBlock? _renderViewerPlaceholderText;
        private StackPanel? _renderViewerControlsPanel;
        private RenderViewerCheckerboardControl? _renderViewerCheckerboard;
        private RenderViewerWaveformControl? _renderViewerWaveform;
        private Action? _renderViewerControlsRefresh;

        private string? _renderViewerPath;
        private EditorHostBridge.AssetPreviewKind? _renderViewerAssetPreviewKind;
        private long _renderViewerFileTicks;
        private string _renderViewerSessionKey = "";
        private int _renderViewerRequestSequence;
        private int _renderViewerAppliedSequence;
        private int _renderViewerPixelWidth;
        private int _renderViewerPixelHeight;
        private bool _renderViewerUpdatingControls;

        private double _renderViewerViewYawDegrees = 0.0;
        private double _renderViewerViewPitchDegrees = 12.0;
        private double _renderViewerViewZoom = 1.0;
        private bool _renderViewerAutoRotate;
        private DateTime _renderViewerLastPlaybackRequestUtc = DateTime.MinValue;

        private WriteableBitmap? _renderViewerBitmap;
        private Bitmap? _renderViewerImageBitmap;

        private double _renderViewerAnimationDuration;
        private double _renderViewerAnimationTime;
        private bool _renderViewerAnimationPlaying;
        private bool _renderViewerAnimationLoop;
        private double _renderViewerAnimationSpeed = 1.0;
        private string _renderViewerAvatarMeshKey = "";

        private string _renderViewerAudioSourceId = "";
        private float _renderViewerAudioVolume = 1.0f;
        private float _renderViewerAudioDuration;
        private double _renderViewerAudioPosition;
        private int _renderViewerAudioSampleRate;
        private int _renderViewerAudioChannels;

        private DateTime _renderViewerLastTickUtc = DateTime.MinValue;
        private DateTime _renderViewerLastMtimePollUtc = DateTime.MinValue;

        private IPointer? _renderViewerCapturedPointer;
        private Point _renderViewerLastPointerPosition;
        private bool _renderViewerDragging;

        private sealed class RenderViewerWaveformControl : Control
        {
            private static readonly IBrush WaveformBackgroundBrush = new SolidColorBrush(Color.Parse("#141414"));
            private static readonly IBrush WaveformBrush = new SolidColorBrush(Color.Parse("#569CD6"));
            private static readonly IBrush WaveformProgressBrush = new SolidColorBrush(Color.Parse("#9CDCFE"));
            private static readonly Pen WaveformCenterPen = new Pen(new SolidColorBrush(Color.Parse("#333333")), 1);

            public float[]? Samples { get; set; }

            public double Progress { get; set; }

            public override void Render(DrawingContext context)
            {
                base.Render(context);

                Rect bounds = new Rect(Bounds.Size);

                if (bounds.Width <= 0 || bounds.Height <= 0)
                    return;

                context.DrawRectangle(WaveformBackgroundBrush, null, bounds);

                double centerY = bounds.Height * 0.5;
                context.DrawLine(WaveformCenterPen, new Point(0, centerY), new Point(bounds.Width, centerY));

                float[]? samples = Samples;

                if (samples == null || samples.Length == 0)
                    return;

                double progress = Math.Clamp(Progress, 0.0, 1.0);
                double step = bounds.Width / samples.Length;
                int playedCount = (int)Math.Round(progress * samples.Length);

                for (int index = 0; index < samples.Length; index++)
                {
                    double amplitude = Math.Clamp(samples[index], 0f, 1f) * bounds.Height * 0.42;
                    double x = index * step;
                    Rect bar = new Rect(x, centerY - amplitude, Math.Max(1.0, step * 0.7), Math.Max(1.0, amplitude * 2.0));
                    context.DrawRectangle(index < playedCount ? WaveformProgressBrush : WaveformBrush, null, bar);
                }
            }
        }

        private sealed class RenderViewerCheckerboardControl : Control
        {
            private const double CellSize = 12.0;
            private static readonly IBrush LightBrush = new SolidColorBrush(Color.Parse("#3A3A3A"));
            private static readonly IBrush DarkBrush = new SolidColorBrush(Color.Parse("#262626"));

            public override void Render(DrawingContext context)
            {
                base.Render(context);

                Rect bounds = new Rect(Bounds.Size);

                if (bounds.Width <= 0 || bounds.Height <= 0)
                    return;

                int columns = (int)Math.Ceiling(bounds.Width / CellSize);
                int rows = (int)Math.Ceiling(bounds.Height / CellSize);

                for (int row = 0; row < rows; row++)
                {
                    for (int column = 0; column < columns; column++)
                    {
                        bool light = (row + column) % 2 == 0;
                        context.DrawRectangle(
                            light ? LightBrush : DarkBrush,
                            null,
                            new Rect(column * CellSize, row * CellSize, CellSize, CellSize));
                    }
                }
            }
        }

        private Control CreateRightDockWorkspace()
        {
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition(1, GridUnitType.Star) { MinHeight = 160 });
            grid.RowDefinitions.Add(new RowDefinition(5, GridUnitType.Pixel));
            grid.RowDefinitions.Add(new RowDefinition(RenderViewerDefaultHeight, GridUnitType.Pixel) { MinHeight = 160 });

            Control viewerPanel = CreateDockContainer("查看器", RightDockSlot);
            Control renderViewerPanel = CreateDockContainer("渲染查看器", CreateRenderViewerContent());

            GridSplitter splitter = new GridSplitter
            {
                Height = 5,
                Background = new SolidColorBrush(Color.Parse("#333333")),
                ResizeDirection = GridResizeDirection.Rows,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            Grid.SetRow(viewerPanel, 0);
            Grid.SetRow(splitter, 1);
            Grid.SetRow(renderViewerPanel, 2);

            grid.Children.Add(viewerPanel);
            grid.Children.Add(splitter);
            grid.Children.Add(renderViewerPanel);

            return grid;
        }

        private Control CreateRenderViewerContent()
        {
            Grid canvas = new Grid
            {
                Background = new SolidColorBrush(Color.Parse("#1A1A1A")),
                ClipToBounds = true
            };

            _renderViewerCheckerboard = new RenderViewerCheckerboardControl
            {
                IsVisible = false,
                IsHitTestVisible = false
            };

            _renderViewerWaveform = new RenderViewerWaveformControl
            {
                IsVisible = false,
                IsHitTestVisible = false
            };

            _renderViewerImage = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                IsHitTestVisible = false
            };

            _renderViewerImageScroller = new ScrollViewer
            {
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Content = _renderViewerImage,
                IsHitTestVisible = false
            };

            _renderViewerPlaceholderText = new TextBlock
            {
                Text = "未选择可预览资源",
                Foreground = new SolidColorBrush(Color.Parse("#9A9A9A")),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(16),
                IsHitTestVisible = false
            };

            canvas.Children.Add(_renderViewerCheckerboard);
            canvas.Children.Add(_renderViewerWaveform);
            canvas.Children.Add(_renderViewerImageScroller);
            canvas.Children.Add(_renderViewerPlaceholderText);

            canvas.PointerPressed += OnRenderViewerPointerPressed;
            canvas.PointerMoved += OnRenderViewerPointerMoved;
            canvas.PointerReleased += OnRenderViewerPointerReleased;
            canvas.PointerCaptureLost += OnRenderViewerPointerCaptureLost;
            canvas.PointerWheelChanged += OnRenderViewerPointerWheelChanged;
            canvas.DoubleTapped += (_, _) => ResetRenderViewerView();
            canvas.SizeChanged += (_, _) =>
            {
                if (_renderViewerAssetPreviewKind == null || string.IsNullOrWhiteSpace(_renderViewerPath))
                    return;

                if (ResolveRenderViewerPixelSize(out int width, out int height) &&
                    (Math.Abs(width - _renderViewerPixelWidth) >= 8 || Math.Abs(height - _renderViewerPixelHeight) >= 8))
                {
                    RequestRenderViewerFrame();
                }
            };

            _renderViewerCanvas = canvas;

            _renderViewerControlsPanel = new StackPanel
            {
                Spacing = 4,
                Margin = new Thickness(8, 6, 8, 8)
            };

            Grid root = new Grid
            {
                RowDefinitions = new RowDefinitions("*,Auto")
            };

            Grid.SetRow(canvas, 0);
            Grid.SetRow(_renderViewerControlsPanel, 1);

            root.Children.Add(canvas);
            root.Children.Add(_renderViewerControlsPanel);

            return root;
        }

        private bool ResolveRenderViewerPixelSize(out int width, out int height)
        {
            width = 0;
            height = 0;

            if (_renderViewerCanvas == null)
                return false;

            double scaling = TopLevel.GetTopLevel(this)?.RenderScaling ?? 1.0;
            double boundsWidth = _renderViewerCanvas.Bounds.Width;
            double boundsHeight = _renderViewerCanvas.Bounds.Height;

            if (boundsWidth <= 0.0 || boundsHeight <= 0.0)
                return false;

            width = (int)Math.Round(Math.Clamp(boundsWidth * scaling, RenderViewerMinPixelSize, RenderViewerMaxPixelSize));
            height = (int)Math.Round(Math.Clamp(boundsHeight * scaling, RenderViewerMinPixelSize, RenderViewerMaxPixelSize));
            return true;
        }

        private void UpdateRenderViewer(string? path, bool isDirectory)
        {
            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
            {
                EditorHostBridge.StopAudioPreview(_renderViewerAudioSourceId);
                _renderViewerAudioSourceId = "";
            }

            _renderViewerAnimationPlaying = false;
            _renderViewerAutoRotate = false;
            ResetRenderViewerPointerState();
            _renderViewerControlsRefresh = null;
            _renderViewerControlsPanel?.Children.Clear();

            if (_renderViewerImage != null)
            {
                _renderViewerImage.Source = null;
                _renderViewerImage.Stretch = Stretch.Uniform;
                _renderViewerImage.HorizontalAlignment = HorizontalAlignment.Stretch;
                _renderViewerImage.VerticalAlignment = VerticalAlignment.Stretch;
            }

            if (_renderViewerBitmap != null)
            {
                _renderViewerBitmap.Dispose();
                _renderViewerBitmap = null;
            }

            if (_renderViewerImageBitmap != null)
            {
                _renderViewerImageBitmap.Dispose();
                _renderViewerImageBitmap = null;
            }

            if (_renderViewerImageScroller != null)
            {
                _renderViewerImageScroller.IsVisible = true;
                _renderViewerImageScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                _renderViewerImageScroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
                _renderViewerImageScroller.IsHitTestVisible = false;
            }

            if (_renderViewerCheckerboard != null)
                _renderViewerCheckerboard.IsVisible = false;

            if (_renderViewerWaveform != null)
            {
                _renderViewerWaveform.IsVisible = false;
                _renderViewerWaveform.Samples = null;
                _renderViewerWaveform.Progress = 0.0;
                _renderViewerWaveform.InvalidateVisual();
            }

            _renderViewerPath = null;
            _renderViewerAssetPreviewKind = null;
            _renderViewerSessionKey = "";
            _renderViewerRequestSequence = 0;
            _renderViewerAppliedSequence = 0;
            _renderViewerPixelWidth = 0;
            _renderViewerPixelHeight = 0;
            _renderViewerFileTicks = 0;
            _renderViewerViewYawDegrees = 0.0;
            _renderViewerViewPitchDegrees = 12.0;
            _renderViewerViewZoom = 1.0;
            _renderViewerAnimationDuration = 0.0;
            _renderViewerAnimationTime = 0.0;
            _renderViewerAnimationLoop = false;
            _renderViewerAnimationSpeed = 1.0;
            _renderViewerAvatarMeshKey = "";
            _renderViewerAudioDuration = 0f;
            _renderViewerAudioPosition = 0.0;
            _renderViewerAudioSampleRate = 0;
            _renderViewerAudioChannels = 0;
            _renderViewerLastPlaybackRequestUtc = DateTime.MinValue;
            _renderViewerLastTickUtc = DateTime.MinValue;
            _renderViewerLastMtimePollUtc = DateTime.MinValue;

            if (_renderViewerPlaceholderText == null ||
                _renderViewerImage == null ||
                _renderViewerImageScroller == null ||
                _renderViewerWaveform == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(path) || isDirectory)
            {
                _renderViewerPlaceholderText.Text = "未选择可预览资源";
                _renderViewerPlaceholderText.IsVisible = true;
                return;
            }

            string fullPath;

            try
            {
                fullPath = Path.GetFullPath(path);
            }
            catch
            {
                _renderViewerPlaceholderText.Text = "该资源不支持渲染预览";
                _renderViewerPlaceholderText.IsVisible = true;
                return;
            }

            long fileTicks = 0;

            try
            {
                fileTicks = File.GetLastWriteTimeUtc(fullPath).Ticks;
            }
            catch
            {
            }

            ResourceIconKind kind = ResolveResourceIconKind(fullPath, false);

            if (kind == ResourceIconKind.ImageFile)
            {
                try
                {
                    using FileStream stream = File.OpenRead(fullPath);
                    _renderViewerImageBitmap = new Bitmap(stream);
                }
                catch (Exception ex)
                {
                    _renderViewerPlaceholderText.Text = "无法加载图片: " + ex.Message;
                    _renderViewerPlaceholderText.IsVisible = true;
                    return;
                }

                _renderViewerPath = fullPath;
                _renderViewerFileTicks = fileTicks;
                _renderViewerSessionKey = $"viewer|{(int)kind}|{fullPath}|{fileTicks}";
                _renderViewerImage.Source = _renderViewerImageBitmap;
                _renderViewerPlaceholderText.IsVisible = false;
                BuildRenderViewerControls(kind);
                return;
            }

            if (kind == ResourceIconKind.AudioFile)
            {
                _renderViewerPath = fullPath;
                _renderViewerFileTicks = fileTicks;
                _renderViewerSessionKey = $"viewer|{(int)kind}|{fullPath}|{fileTicks}";

                EditorHostBridge.AudioPreviewWaveform? waveform = null;

                try
                {
                    waveform = EditorHostBridge.GetAudioPreviewWaveform(fullPath, RenderViewerWaveformPointCount);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.ToString());
                }

                if (waveform == null || waveform.Samples.Length == 0)
                {
                    _renderViewerPlaceholderText.Text = "无法读取音频波形";
                    _renderViewerPlaceholderText.IsVisible = true;
                    BuildRenderViewerControls(kind);
                    return;
                }

                _renderViewerAudioDuration = (float)waveform.DurationSeconds;
                _renderViewerAudioSampleRate = waveform.SampleRate;
                _renderViewerAudioChannels = waveform.Channels;
                _renderViewerWaveform.Samples = waveform.Samples;
                _renderViewerWaveform.Progress = 0.0;
                _renderViewerWaveform.IsVisible = true;
                _renderViewerImageScroller.IsVisible = false;
                _renderViewerWaveform.InvalidateVisual();
                _renderViewerPlaceholderText.IsVisible = false;
                BuildRenderViewerControls(kind);
                return;
            }

            EditorHostBridge.AssetPreviewKind previewKind;

            switch (kind)
            {
                case ResourceIconKind.MaterialJsonFile:
                    previewKind = EditorHostBridge.AssetPreviewKind.Material;
                    _renderViewerViewPitchDegrees = 0.0;
                    break;

                case ResourceIconKind.PrefabJsonFile:
                    previewKind = EditorHostBridge.AssetPreviewKind.Prefab;
                    break;

                case ResourceIconKind.VrmFile:
                    previewKind = EditorHostBridge.AssetPreviewKind.Avatar;
                    break;

                case ResourceIconKind.VrmaFile:
                case ResourceIconKind.AnimationClipJsonFile:
                    previewKind = EditorHostBridge.AssetPreviewKind.AnimationClip;
                    break;

                default:
                    _renderViewerPlaceholderText.Text = "该资源不支持渲染预览";
                    _renderViewerPlaceholderText.IsVisible = true;
                    return;
            }

            _renderViewerPath = fullPath;
            _renderViewerFileTicks = fileTicks;
            _renderViewerAssetPreviewKind = previewKind;
            _renderViewerViewYawDegrees = 0.0;
            _renderViewerViewZoom = 1.0;
            _renderViewerSessionKey = $"viewer|{(int)previewKind}|{fullPath}|{fileTicks}";

            if (previewKind == EditorHostBridge.AssetPreviewKind.AnimationClip)
            {
                AnimationClipData? clipData = null;

                try
                {
                    if (string.Equals(Path.GetExtension(fullPath), ".vrma", StringComparison.OrdinalIgnoreCase))
                        VrmaConverter.TryConvert(fullPath, out clipData, out _);
                    else
                        clipData = EditorHostBridge.LoadAnimationClip(fullPath);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine(ex.ToString());
                }

                _renderViewerAnimationDuration = clipData?.Duration ?? 0.0;
                _renderViewerAnimationLoop = clipData?.Loop ?? false;
                _renderViewerAnimationTime = 0.0;

                List<string> vrmKeys = CollectAssetKeys("*.vrm", false)
                    .Where(k => string.Equals(Path.GetExtension(k), ".vrm", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                string assetRootPath = ResolveSceneAssetRoot(fullPath);
                string assetRelativeKey = Path.GetRelativePath(assetRootPath, fullPath).Replace('\\', '/');
                string clipDirectory = Path.GetDirectoryName(assetRelativeKey) ?? string.Empty;

                _renderViewerAvatarMeshKey =
                    vrmKeys.FirstOrDefault(k => string.Equals(Path.GetDirectoryName(k), clipDirectory, StringComparison.OrdinalIgnoreCase))
                    ?? vrmKeys.FirstOrDefault()
                    ?? string.Empty;

                BuildRenderViewerControls(kind);

                if (string.IsNullOrWhiteSpace(_renderViewerAvatarMeshKey))
                {
                    _renderViewerPlaceholderText.Text = "未找到可用角色载体(.vrm)";
                    _renderViewerPlaceholderText.IsVisible = true;
                    return;
                }
            }
            else
            {
                BuildRenderViewerControls(kind);
            }

            _renderViewerPlaceholderText.Text = "正在渲染...";
            _renderViewerPlaceholderText.IsVisible = true;
            RequestRenderViewerFrame();
        }

        private void BuildRenderViewerControls(ResourceIconKind kind)
        {
            if (_renderViewerControlsPanel == null)
                return;

            _renderViewerControlsPanel.Children.Clear();
            _renderViewerControlsRefresh = null;

            StackPanel rows = _renderViewerControlsPanel;

            void AddControlRow(params Control[] controls)
            {
                StackPanel row = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Spacing = 6,
                    VerticalAlignment = VerticalAlignment.Center
                };

                foreach (Control control in controls)
                    row.Children.Add(control);

                rows.Children.Add(row);
            }

            void AddCommon3DControls()
            {
                Button resetButton = CreateTextCommandButton("重置视角", 80);
                CheckBox autoRotateCheckBox = new CheckBox
                {
                    Content = "自动旋转",
                    IsChecked = _renderViewerAutoRotate,
                    Foreground = Brushes.White,
                    VerticalAlignment = VerticalAlignment.Center
                };

                resetButton.Click += (_, _) => ResetRenderViewerView();
                autoRotateCheckBox.Click += (_, _) =>
                {
                    _renderViewerAutoRotate = autoRotateCheckBox.IsChecked == true;
                    _renderViewerLastTickUtc = DateTime.UtcNow;
                    _renderViewerLastPlaybackRequestUtc = DateTime.MinValue;
                };

                AddControlRow(resetButton, autoRotateCheckBox);
            }

            switch (kind)
            {
                case ResourceIconKind.MaterialJsonFile:
                case ResourceIconKind.PrefabJsonFile:
                case ResourceIconKind.VrmFile:
                    AddCommon3DControls();
                    break;

                case ResourceIconKind.VrmaFile:
                case ResourceIconKind.AnimationClipJsonFile:
                    {
                        List<string> vrmKeys = CollectAssetKeys("*.vrm", false)
                            .Where(k => string.Equals(Path.GetExtension(k), ".vrm", StringComparison.OrdinalIgnoreCase))
                            .ToList();

                        ComboBox avatarCombo = new ComboBox
                        {
                            ItemsSource = vrmKeys,
                            SelectedItem = vrmKeys.Contains(_renderViewerAvatarMeshKey) ? _renderViewerAvatarMeshKey : vrmKeys.FirstOrDefault(),
                            Width = 200,
                            Height = 28,
                            MinHeight = 28,
                            IsEnabled = vrmKeys.Count > 0,
                            HorizontalAlignment = HorizontalAlignment.Left,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        avatarCombo.SelectionChanged += (_, _) =>
                        {
                            if (_renderViewerUpdatingControls)
                                return;

                            string selected = avatarCombo.SelectedItem as string ?? string.Empty;

                            if (string.Equals(selected, _renderViewerAvatarMeshKey, StringComparison.Ordinal))
                                return;

                            _renderViewerAvatarMeshKey = selected;
                            _renderViewerAnimationPlaying = false;
                            _renderViewerControlsRefresh?.Invoke();

                            if (!string.IsNullOrWhiteSpace(_renderViewerAvatarMeshKey) && _renderViewerPlaceholderText != null)
                            {
                                _renderViewerPlaceholderText.Text = "正在渲染...";
                                _renderViewerPlaceholderText.IsVisible = true;
                                RequestRenderViewerFrame();
                            }
                        };

                        AddControlRow(new TextBlock
                        {
                            Text = "载体",
                            Foreground = new SolidColorBrush(Color.Parse("#DDDDDD")),
                            VerticalAlignment = VerticalAlignment.Center
                        }, avatarCombo);

                        Button playButton = CreateTextCommandButton(_renderViewerAnimationPlaying ? "暂停" : "播放", 64);
                        Button firstFrameButton = CreateTextCommandButton("首帧", 64);
                        Button lastFrameButton = CreateTextCommandButton("末帧", 64);
                        CheckBox loopCheckBox = new CheckBox
                        {
                            Content = "循环",
                            IsChecked = _renderViewerAnimationLoop,
                            Foreground = Brushes.White,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        Slider progressSlider = new Slider
                        {
                            Minimum = 0.0,
                            Maximum = Math.Max(0.001, _renderViewerAnimationDuration),
                            Value = Math.Clamp(_renderViewerAnimationTime, 0.0, Math.Max(0.001, _renderViewerAnimationDuration)),
                            Width = 196,
                            MinHeight = 28,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        TextBlock timeText = new TextBlock
                        {
                            Foreground = new SolidColorBrush(Color.Parse("#BBBBBB")),
                            VerticalAlignment = VerticalAlignment.Center,
                            FontSize = 11
                        };

                        ComboBox speedCombo = new ComboBox
                        {
                            ItemsSource = new[] { "0.5x", "1x", "1.5x", "2x" },
                            SelectedIndex = _renderViewerAnimationSpeed <= 0.5 ? 0 : (_renderViewerAnimationSpeed <= 1.0 ? 1 : (_renderViewerAnimationSpeed <= 1.5 ? 2 : 3)),
                            Width = 72,
                            Height = 28,
                            MinHeight = 28,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        void RefreshAnimationControls()
                        {
                            _renderViewerUpdatingControls = true;

                            double duration = Math.Max(0.001, _renderViewerAnimationDuration);
                            progressSlider.Maximum = duration;
                            progressSlider.Value = Math.Clamp(_renderViewerAnimationTime, 0.0, duration);
                            progressSlider.IsEnabled = _renderViewerAnimationDuration > 0.0 && !string.IsNullOrWhiteSpace(_renderViewerAvatarMeshKey);
                            playButton.Content = _renderViewerAnimationPlaying ? "暂停" : "播放";
                            timeText.Text = string.Format(
                                CultureInfo.InvariantCulture,
                                "{0:0.00} / {1:0.00}",
                                _renderViewerAnimationTime,
                                _renderViewerAnimationDuration);

                            _renderViewerUpdatingControls = false;
                        }

                        playButton.Click += (_, _) =>
                        {
                            if (string.IsNullOrWhiteSpace(_renderViewerAvatarMeshKey) || _renderViewerAnimationDuration <= 0.0)
                                return;

                            if (!_renderViewerAnimationPlaying && _renderViewerAnimationTime >= _renderViewerAnimationDuration - 0.001)
                                _renderViewerAnimationTime = 0.0;

                            _renderViewerAnimationPlaying = !_renderViewerAnimationPlaying;
                            _renderViewerLastTickUtc = DateTime.UtcNow;
                            _renderViewerLastPlaybackRequestUtc = DateTime.MinValue;
                            RefreshAnimationControls();

                            if (_renderViewerAnimationPlaying)
                                RequestRenderViewerFrame();
                        };

                        firstFrameButton.Click += (_, _) =>
                        {
                            _renderViewerAnimationPlaying = false;
                            _renderViewerAnimationTime = 0.0;
                            RefreshAnimationControls();
                            RequestRenderViewerFrame();
                        };

                        lastFrameButton.Click += (_, _) =>
                        {
                            _renderViewerAnimationPlaying = false;
                            _renderViewerAnimationTime = _renderViewerAnimationDuration;
                            RefreshAnimationControls();
                            RequestRenderViewerFrame();
                        };

                        loopCheckBox.Click += (_, _) =>
                        {
                            _renderViewerAnimationLoop = loopCheckBox.IsChecked == true;
                        };

                        progressSlider.PropertyChanged += (_, e) =>
                        {
                            if (e.Property != Slider.ValueProperty)
                                return;

                            if (_renderViewerUpdatingControls)
                                return;

                            _renderViewerAnimationTime = Math.Clamp(progressSlider.Value, 0.0, Math.Max(0.0, _renderViewerAnimationDuration));
                            timeText.Text = string.Format(
                                CultureInfo.InvariantCulture,
                                "{0:0.00} / {1:0.00}",
                                _renderViewerAnimationTime,
                                _renderViewerAnimationDuration);
                            RequestRenderViewerFrame();
                        };

                        speedCombo.SelectionChanged += (_, _) =>
                        {
                            if (_renderViewerUpdatingControls)
                                return;

                            int index = speedCombo.SelectedIndex;
                            _renderViewerAnimationSpeed = index == 0 ? 0.5 : (index == 1 ? 1.0 : (index == 2 ? 1.5 : 2.0));
                        };

                        AddControlRow(playButton, firstFrameButton, lastFrameButton, loopCheckBox);
                        AddControlRow(progressSlider, timeText);
                        AddControlRow(new TextBlock
                        {
                            Text = "速度",
                            Foreground = new SolidColorBrush(Color.Parse("#DDDDDD")),
                            VerticalAlignment = VerticalAlignment.Center
                        }, speedCombo);
                        AddCommon3DControls();

                        _renderViewerControlsRefresh = RefreshAnimationControls;
                        RefreshAnimationControls();
                        break;
                    }

                case ResourceIconKind.ImageFile:
                    {
                        Button fitButton = CreateTextCommandButton("适应", 64);
                        Button actualButton = CreateTextCommandButton("1:1", 64);
                        CheckBox checkerboardCheckBox = new CheckBox
                        {
                            Content = "棋盘格",
                            IsChecked = false,
                            Foreground = Brushes.White,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        fitButton.Click += (_, _) =>
                        {
                            if (_renderViewerImage == null || _renderViewerImageScroller == null)
                                return;

                            _renderViewerImage.Stretch = Stretch.Uniform;
                            _renderViewerImage.HorizontalAlignment = HorizontalAlignment.Stretch;
                            _renderViewerImage.VerticalAlignment = VerticalAlignment.Stretch;
                            _renderViewerImageScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
                            _renderViewerImageScroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
                            _renderViewerImageScroller.IsHitTestVisible = false;
                        };

                        actualButton.Click += (_, _) =>
                        {
                            if (_renderViewerImage == null || _renderViewerImageScroller == null)
                                return;

                            _renderViewerImage.Stretch = Stretch.None;
                            _renderViewerImage.HorizontalAlignment = HorizontalAlignment.Left;
                            _renderViewerImage.VerticalAlignment = VerticalAlignment.Top;
                            _renderViewerImageScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Auto;
                            _renderViewerImageScroller.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
                            _renderViewerImageScroller.IsHitTestVisible = true;
                        };

                        checkerboardCheckBox.Click += (_, _) =>
                        {
                            if (_renderViewerCheckerboard != null)
                                _renderViewerCheckerboard.IsVisible = checkerboardCheckBox.IsChecked == true;
                        };

                        AddControlRow(fitButton, actualButton, checkerboardCheckBox);

                        if (_renderViewerImageBitmap != null)
                        {
                            AddControlRow(new TextBlock
                            {
                                Text = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0} x {1}",
                                    _renderViewerImageBitmap.PixelSize.Width,
                                    _renderViewerImageBitmap.PixelSize.Height),
                                Foreground = new SolidColorBrush(Color.Parse("#9A9A9A")),
                                VerticalAlignment = VerticalAlignment.Center
                            });
                        }

                        break;
                    }

                case ResourceIconKind.AudioFile:
                    {
                        Button playButton = CreateTextCommandButton("播放", 64);
                        Slider progressSlider = new Slider
                        {
                            Minimum = 0.0,
                            Maximum = Math.Max(0.001, _renderViewerAudioDuration),
                            Value = 0.0,
                            Width = 206,
                            MinHeight = 28,
                            IsEnabled = _renderViewerAudioDuration > 0f && _renderViewerWaveform?.Samples != null,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        TextBlock timeText = new TextBlock
                        {
                            Foreground = new SolidColorBrush(Color.Parse("#BBBBBB")),
                            VerticalAlignment = VerticalAlignment.Center,
                            FontSize = 11
                        };
                        Slider volumeSlider = new Slider
                        {
                            Minimum = 0.0,
                            Maximum = 100.0,
                            Value = _renderViewerAudioVolume * 100.0,
                            Width = 140,
                            MinHeight = 28,
                            VerticalAlignment = VerticalAlignment.Center
                        };

                        void RefreshAudioControls()
                        {
                            _renderViewerUpdatingControls = true;

                            double duration = Math.Max(0.001, _renderViewerAudioDuration);
                            progressSlider.Maximum = duration;
                            progressSlider.Value = Math.Clamp(_renderViewerAudioPosition, 0.0, duration);
                            playButton.Content = string.IsNullOrWhiteSpace(_renderViewerAudioSourceId) ? "播放" : "停止";
                            timeText.Text = string.Format(
                                CultureInfo.InvariantCulture,
                                "{0:0.00} / {1:0.00}",
                                _renderViewerAudioPosition,
                                _renderViewerAudioDuration);

                            if (_renderViewerWaveform != null)
                            {
                                _renderViewerWaveform.Progress = _renderViewerAudioDuration > 0f
                                    ? _renderViewerAudioPosition / _renderViewerAudioDuration
                                    : 0.0;
                                _renderViewerWaveform.InvalidateVisual();
                            }

                            _renderViewerUpdatingControls = false;
                        }

                        playButton.Click += (_, _) =>
                        {
                            if (_renderViewerWaveform?.Samples == null || string.IsNullOrWhiteSpace(_renderViewerPath))
                                return;

                            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
                            {
                                EditorHostBridge.StopAudioPreview(_renderViewerAudioSourceId);
                                _renderViewerAudioSourceId = "";
                                _renderViewerAudioPosition = 0.0;
                                RefreshAudioControls();
                                return;
                            }

                            if (_renderViewerAudioPosition >= _renderViewerAudioDuration - 0.001)
                                _renderViewerAudioPosition = 0.0;

                            string sourceId = EditorHostBridge.PlayAudioPreview(_renderViewerPath, _renderViewerAudioVolume);

                            if (string.IsNullOrWhiteSpace(sourceId))
                            {
                                if (_renderViewerPlaceholderText != null)
                                {
                                    _renderViewerPlaceholderText.Text = "音频播放不可用";
                                    _renderViewerPlaceholderText.IsVisible = true;
                                }

                                return;
                            }

                            _renderViewerAudioSourceId = sourceId;

                            if (_renderViewerAudioPosition > 0.0)
                                EditorHostBridge.SetAudioPreviewPosition(sourceId, (float)_renderViewerAudioPosition);

                            RefreshAudioControls();
                        };

                        progressSlider.PropertyChanged += (_, e) =>
                        {
                            if (e.Property != Slider.ValueProperty)
                                return;

                            if (_renderViewerUpdatingControls)
                                return;

                            _renderViewerAudioPosition = Math.Clamp(progressSlider.Value, 0.0, Math.Max(0.0, _renderViewerAudioDuration));

                            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
                                EditorHostBridge.SetAudioPreviewPosition(_renderViewerAudioSourceId, (float)_renderViewerAudioPosition);

                            if (_renderViewerWaveform != null)
                            {
                                _renderViewerWaveform.Progress = _renderViewerAudioDuration > 0f
                                    ? _renderViewerAudioPosition / _renderViewerAudioDuration
                                    : 0.0;
                                _renderViewerWaveform.InvalidateVisual();
                            }

                            timeText.Text = string.Format(
                                CultureInfo.InvariantCulture,
                                "{0:0.00} / {1:0.00}",
                                _renderViewerAudioPosition,
                                _renderViewerAudioDuration);
                        };

                        volumeSlider.PropertyChanged += (_, e) =>
                        {
                            if (e.Property != Slider.ValueProperty)
                                return;

                            if (_renderViewerUpdatingControls)
                                return;

                            _renderViewerAudioVolume = (float)Math.Clamp(volumeSlider.Value / 100.0, 0.0, 1.0);

                            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
                                EditorHostBridge.SetAudioPreviewVolume(_renderViewerAudioSourceId, _renderViewerAudioVolume);
                        };

                        AddControlRow(playButton, progressSlider);
                        AddControlRow(timeText, new TextBlock
                        {
                            Text = "音量",
                            Foreground = new SolidColorBrush(Color.Parse("#DDDDDD")),
                            VerticalAlignment = VerticalAlignment.Center
                        }, volumeSlider);

                        if (_renderViewerAudioDuration > 0f)
                        {
                            AddControlRow(new TextBlock
                            {
                                Text = string.Format(
                                    CultureInfo.InvariantCulture,
                                    "{0} Hz / {1}ch",
                                    _renderViewerAudioSampleRate,
                                    _renderViewerAudioChannels),
                                Foreground = new SolidColorBrush(Color.Parse("#9A9A9A")),
                                VerticalAlignment = VerticalAlignment.Center
                            });
                        }

                        _renderViewerControlsRefresh = RefreshAudioControls;
                        RefreshAudioControls();
                        break;
                    }
            }
        }

        private void RequestRenderViewerFrame()
        {
            string? viewerPath = _renderViewerPath;

            if (string.IsNullOrWhiteSpace(viewerPath) || !_renderViewerAssetPreviewKind.HasValue)
                return;

            EditorHostBridge.AssetPreviewKind previewKind = _renderViewerAssetPreviewKind.Value;

            if (previewKind == EditorHostBridge.AssetPreviewKind.AnimationClip && string.IsNullOrWhiteSpace(_renderViewerAvatarMeshKey))
                return;

            if (!ResolveRenderViewerPixelSize(out int pixelWidth, out int pixelHeight))
            {
                pixelWidth = 256;
                pixelHeight = 256;
            }

            _renderViewerPixelWidth = pixelWidth;
            _renderViewerPixelHeight = pixelHeight;

            try
            {
                string assetRootPath = ResolveSceneAssetRoot(viewerPath);

                if (!string.Equals(_assetPreviewRequestedAssetRoot, assetRootPath, StringComparison.OrdinalIgnoreCase))
                {
                    EditorHostBridge.SetAssetRootAndReloadAssets(assetRootPath);
                    _assetPreviewRequestedAssetRoot = assetRootPath;
                }

                _renderViewerRequestSequence++;

                double? animationTime = previewKind == EditorHostBridge.AssetPreviewKind.AnimationClip
                    ? _renderViewerAnimationTime
                    : null;

                string requestKey = $"{_renderViewerSessionKey}|s{_renderViewerRequestSequence}";

                EditorHostBridge.AssetPreviewRequest request = CreateAssetPreviewRequest(
                    viewerPath,
                    previewKind,
                    pixelWidth,
                    pixelHeight,
                    requestKey,
                    _renderViewerViewYawDegrees,
                    _renderViewerViewPitchDegrees,
                    _renderViewerViewZoom,
                    animationTime,
                    _renderViewerSessionKey,
                    _renderViewerRequestSequence,
                    _renderViewerAvatarMeshKey);

                _renderViewerLastPlaybackRequestUtc = DateTime.UtcNow;
                EditorHostBridge.QueueRenderViewerPreview(request);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(ex.ToString());

                if (_renderViewerPlaceholderText != null)
                {
                    _renderViewerPlaceholderText.Text = "无法渲染预览";
                    _renderViewerPlaceholderText.IsVisible = true;
                }
            }
        }

        private void ApplyRenderViewerPreviewResult(EditorHostBridge.AssetPreviewResult result)
        {
            if (string.IsNullOrWhiteSpace(_renderViewerSessionKey) ||
                !string.Equals(result.ViewerSessionKey, _renderViewerSessionKey, StringComparison.Ordinal))
            {
                return;
            }

            if (result.Sequence < _renderViewerAppliedSequence)
                return;

            _renderViewerAppliedSequence = result.Sequence;

            if (_renderViewerPlaceholderText == null ||
                _renderViewerImage == null ||
                _renderViewerImageScroller == null)
            {
                return;
            }

            if (result.Frame == null || result.Frame.Width <= 0 || result.Frame.Height <= 0)
            {
                _renderViewerImage.Source = null;
                _renderViewerPlaceholderText.Text = "无法渲染预览";
                _renderViewerPlaceholderText.IsVisible = true;
                return;
            }

            EditorRenderedFrame frame = result.Frame;

            if (_renderViewerBitmap == null ||
                _renderViewerBitmap.PixelSize.Width != frame.Width ||
                _renderViewerBitmap.PixelSize.Height != frame.Height)
            {
                _renderViewerImage.Source = null;
                _renderViewerBitmap?.Dispose();
                _renderViewerBitmap = new WriteableBitmap(
                    new PixelSize(frame.Width, frame.Height),
                    new Vector(96, 96),
                    PixelFormat.Rgba8888,
                    AlphaFormat.Unpremul);
            }

            using (ILockedFramebuffer locked = _renderViewerBitmap.Lock())
            {
                int srcStride = frame.Width * 4;
                IntPtr dstBase = locked.Address;

                for (int row = 0; row < frame.Height; row++)
                {
                    int srcRow = frame.Height - 1 - row;
                    int srcOffset = srcRow * srcStride;
                    IntPtr dstRowPtr = IntPtr.Add(dstBase, row * locked.RowBytes);
                    Marshal.Copy(frame.PixelsRgba, srcOffset, dstRowPtr, srcStride);
                }
            }

            _renderViewerImage.Source = _renderViewerBitmap;
            _renderViewerImage.Stretch = Stretch.Uniform;
            _renderViewerImage.HorizontalAlignment = HorizontalAlignment.Stretch;
            _renderViewerImage.VerticalAlignment = VerticalAlignment.Stretch;
            _renderViewerImageScroller.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _renderViewerImageScroller.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
            _renderViewerImageScroller.IsHitTestVisible = false;
            _renderViewerPlaceholderText.IsVisible = false;
            _renderViewerImage.InvalidateVisual();
            _renderViewerImageScroller.InvalidateVisual();
            _renderViewerCanvas?.InvalidateVisual();

            if (result.AnimationDurationSeconds > 0.0 &&
                _renderViewerAssetPreviewKind == EditorHostBridge.AssetPreviewKind.AnimationClip)
            {
                _renderViewerAnimationDuration = result.AnimationDurationSeconds;
                _renderViewerAnimationTime = Math.Clamp(_renderViewerAnimationTime, 0.0, _renderViewerAnimationDuration);
            }

            _renderViewerControlsRefresh?.Invoke();
        }

        private void ResetRenderViewerView()
        {
            if (_renderViewerAssetPreviewKind == null)
                return;

            _renderViewerViewYawDegrees = 0.0;
            _renderViewerViewPitchDegrees = _renderViewerAssetPreviewKind == EditorHostBridge.AssetPreviewKind.Material ? 0.0 : 12.0;
            _renderViewerViewZoom = 1.0;
            RequestRenderViewerFrame();
        }

        public void TickRenderViewer()
        {
            if (_renderViewerPath == null || _renderViewerCanvas == null)
                return;

            DateTime now = DateTime.UtcNow;

            if (_renderViewerLastMtimePollUtc == DateTime.MinValue ||
                (now - _renderViewerLastMtimePollUtc).TotalSeconds >= RenderViewerMtimePollIntervalSeconds)
            {
                _renderViewerLastMtimePollUtc = now;

                long currentTicks;

                try
                {
                    currentTicks = File.GetLastWriteTimeUtc(_renderViewerPath).Ticks;
                }
                catch
                {
                    currentTicks = _renderViewerFileTicks;
                }

                if (currentTicks != _renderViewerFileTicks)
                {
                    string changedPath = _renderViewerPath;
                    UpdateRenderViewer(changedPath, false);
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
            {
                bool playing = EditorHostBridge.IsAudioPreviewPlaying(_renderViewerAudioSourceId);

                if (playing)
                {
                    _renderViewerAudioPosition = EditorHostBridge.GetAudioPreviewPosition(_renderViewerAudioSourceId);
                }
                else
                {
                    _renderViewerAudioSourceId = "";
                    _renderViewerAudioPosition = _renderViewerAudioDuration;
                }

                _renderViewerControlsRefresh?.Invoke();
            }

            double deltaSeconds = 0.0;

            if (_renderViewerLastTickUtc != DateTime.MinValue)
                deltaSeconds = Math.Clamp((now - _renderViewerLastTickUtc).TotalSeconds, 0.0, 0.2);

            _renderViewerLastTickUtc = now;

            bool shouldRequest = false;

            if (_renderViewerAnimationPlaying && _renderViewerAnimationDuration > 0.0)
            {
                double next = _renderViewerAnimationTime + deltaSeconds * _renderViewerAnimationSpeed;

                if (next >= _renderViewerAnimationDuration)
                {
                    if (_renderViewerAnimationLoop)
                    {
                        next %= _renderViewerAnimationDuration;
                    }
                    else
                    {
                        next = _renderViewerAnimationDuration;
                        _renderViewerAnimationPlaying = false;
                    }
                }

                _renderViewerAnimationTime = next;
                _renderViewerControlsRefresh?.Invoke();
                shouldRequest = true;
            }

            if (_renderViewerAutoRotate && _renderViewerAssetPreviewKind.HasValue)
            {
                _renderViewerViewYawDegrees = (_renderViewerViewYawDegrees + RenderViewerAutoRotateDegreesPerSecond * deltaSeconds) % 360.0;
                shouldRequest = true;
            }

            if (shouldRequest &&
                _renderViewerAppliedSequence >= _renderViewerRequestSequence &&
                (now - _renderViewerLastPlaybackRequestUtc).TotalSeconds >= RenderViewerPlaybackMinRequestIntervalSeconds)
            {
                RequestRenderViewerFrame();
            }
        }

        private void DisposeRenderViewer()
        {
            if (!string.IsNullOrWhiteSpace(_renderViewerAudioSourceId))
            {
                EditorHostBridge.StopAudioPreview(_renderViewerAudioSourceId);
                _renderViewerAudioSourceId = "";
            }

            _renderViewerAnimationPlaying = false;
            _renderViewerAutoRotate = false;
            ResetRenderViewerPointerState();
            _renderViewerControlsRefresh = null;

            if (_renderViewerImage != null)
                _renderViewerImage.Source = null;

            if (_renderViewerBitmap != null)
            {
                _renderViewerBitmap.Dispose();
                _renderViewerBitmap = null;
            }

            if (_renderViewerImageBitmap != null)
            {
                _renderViewerImageBitmap.Dispose();
                _renderViewerImageBitmap = null;
            }

            _renderViewerPath = null;
            _renderViewerAssetPreviewKind = null;
            _renderViewerSessionKey = "";
        }

        private void OnRenderViewerPointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (_renderViewerAssetPreviewKind == null || _renderViewerCanvas == null)
                return;

            PointerPoint point = e.GetCurrentPoint(_renderViewerCanvas);

            if (point.Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
                return;

            _renderViewerDragging = true;
            _renderViewerCapturedPointer = e.Pointer;
            _renderViewerLastPointerPosition = point.Position;
            e.Pointer.Capture(_renderViewerCanvas);
            e.Handled = true;
        }

        private void OnRenderViewerPointerMoved(object? sender, PointerEventArgs e)
        {
            if (!_renderViewerDragging || _renderViewerCanvas == null || _renderViewerAssetPreviewKind == null)
                return;

            if (_renderViewerCapturedPointer != null && e.Pointer != _renderViewerCapturedPointer)
                return;

            Point currentPosition = e.GetPosition(_renderViewerCanvas);
            Vector delta = currentPosition - _renderViewerLastPointerPosition;
            _renderViewerLastPointerPosition = currentPosition;

            if (delta.X == 0.0 && delta.Y == 0.0)
                return;

            _renderViewerViewYawDegrees += delta.X * RenderViewerRotateSensitivity;
            _renderViewerViewPitchDegrees = Math.Clamp(
                _renderViewerViewPitchDegrees + delta.Y * RenderViewerRotateSensitivity,
                -85.0,
                85.0);
            RequestRenderViewerFrame();
            e.Handled = true;
        }

        private void OnRenderViewerPointerReleased(object? sender, PointerReleasedEventArgs e)
        {
            if (!_renderViewerDragging)
                return;

            ResetRenderViewerPointerState();
            e.Handled = true;
        }

        private void OnRenderViewerPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
        {
            ResetRenderViewerPointerState();
        }

        private void OnRenderViewerPointerWheelChanged(object? sender, PointerWheelEventArgs e)
        {
            if (_renderViewerAssetPreviewKind == null || _renderViewerCanvas == null)
                return;

            if (e.Delta.Y == 0.0)
                return;

            _renderViewerViewZoom = Math.Clamp(
                _renderViewerViewZoom * Math.Exp(-e.Delta.Y * 0.12),
                0.3,
                4.0);
            RequestRenderViewerFrame();
            e.Handled = true;
        }

        private void ResetRenderViewerPointerState()
        {
            _renderViewerDragging = false;

            if (_renderViewerCapturedPointer != null)
            {
                _renderViewerCapturedPointer.Capture(null);
                _renderViewerCapturedPointer = null;
            }
        }
    }
}

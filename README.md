# Facial Recognition System

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?logo=dotnet&logoColor=white)
![WPF](https://img.shields.io/badge/UI-WPF-0078D4)
![Platform](https://img.shields.io/badge/platform-Windows-0078D4?logo=windows&logoColor=white)
![Emgu.CV](https://img.shields.io/badge/Emgu.CV-4.13-orange)
![Tests](https://img.shields.io/badge/tests-xUnit-25A162)

A WPF desktop application that enrolls faces from a live webcam feed and recognizes them in real time, built on [Emgu CV](https://www.emgu.com/) (the .NET wrapper for OpenCV) and modern OpenCV deep-learning face models — no cloud services, no external APIs, everything runs locally on CPU.

| Enroll | Recognize |
|---|---|
| Capture a snapshot, name it, and save the embedding | Live camera feed with bounding boxes and matched names |

## Features

- **Live camera preview** with a clean, dark-themed UI and two dedicated tabs: **Enroll** and **Recognize**.
- **Face enrollment** — capture a snapshot, type a name, and store the face's embedding locally.
- **Real-time recognition** — every enrolled person is detected and labeled live, with a similarity score, as soon as they're in frame.
- **Fully offline** — face detection and recognition run entirely on-device via ONNX models; no network calls, no telemetry.
- **Persistent storage** — enrolled faces survive app restarts, saved as JSON on disk.
- **Unit-tested core logic** — matching and persistence logic is covered by an xUnit test suite independent of any camera or GPU.

## How it works

The recognition pipeline is the same for both enrollment and live recognition:

```
 Webcam ──▶ FaceDetectorYN (YuNet)  ──▶  FaceRecognizerSF (SFace)  ──▶  Cosine similarity match
            "where are the faces?"       "what's this face's          "whose face is this,
                                           128-d embedding?"            and how confident?"
```

1. **Detection** — [`FaceDetectorYN`](https://github.com/opencv/opencv_zoo/tree/main/models/face_detection_yunet) (the YuNet ONNX model) locates every face in a frame, returning a bounding box, 5 facial landmarks, and a confidence score per face.
2. **Embedding** — [`FaceRecognizerSF`](https://github.com/opencv/opencv_zoo/tree/main/models/face_recognition_sface) (the SFace ONNX model) uses the landmarks to align and crop each face, then extracts a 128-dimensional embedding vector that numerically represents that face.
3. **Matching** — embeddings are compared using cosine similarity (via `FaceRecognizerSF.Match`, so no separate ONNX Runtime dependency is needed). A detected face is labeled with the enrolled person whose embedding is most similar, as long as the score clears a minimum threshold; otherwise it's labeled "Unknown".
4. **Storage** — enrolled people are stored as `{ name, embedding, enrolledAt }` records in a local JSON file at `%AppData%\FacialRecognitionSystem\faces.json`.

## Project structure

```
├── src/
│   ├── FacialRecognitionSystem.Core/      # Camera, detection, embedding, matching, storage — no UI dependencies
│   │   ├── Camera/CameraService.cs        # Background camera capture loop
│   │   ├── Recognition/                   # FaceDetectionService, FaceEmbeddingService, FaceMatcher, DetectedFace
│   │   ├── Storage/FaceDatabase.cs        # JSON-backed enrolled-face store
│   │   └── Models/                        # EnrolledFace, RecognitionResult
│   └── FacialRecognitionSystem.App/       # WPF app (MVVM, CommunityToolkit.Mvvm)
│       ├── MainWindow.xaml(.cs)           # Hosts the Enroll/Recognize tabs, owns shared services
│       ├── ViewModels/                    # EnrollViewModel, RecognizeViewModel
│       ├── Views/                         # EnrollView, RecognizeView
│       └── Imaging/MatImageConverter.cs   # OpenCV Mat → WPF BitmapSource conversion
├── tests/FacialRecognitionSystem.Tests/   # xUnit tests for FaceDatabase and FaceMatcher (pure logic, no camera/model I/O)
└── models/                                 # ONNX models (downloaded from opencv_zoo), copied to the build output
```

## Prerequisites

- **Windows** (WPF is Windows-only)
- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- A webcam (built-in or USB)

## Getting started

```bash
git clone https://github.com/Akpadja-Israel-Mawuenyega/CSharp_Facial_Recognition_System.git
cd CSharp_Facial_Recognition_System

dotnet build FacialRecognitionSystem.sln
dotnet run --project src/FacialRecognitionSystem.App/FacialRecognitionSystem.App.csproj
```

The `models/*.onnx` files are already included in the repository and are copied to the app's output directory automatically on build — no separate download step is required.

## Usage

1. Launch the app — it opens on the **Enroll** tab with your webcam feed already streaming.
2. Make sure exactly one face is visible in frame, type a name, and click **Capture & Enroll**.
3. The newly enrolled person appears in the **Enrolled people** list (with a **Delete** button to remove them later).
4. Switch to the **Recognize** tab to see live detections: every face in frame gets a green bounding box labeled with the best-matching enrolled name and similarity score, or `Unknown` if no enrolled face is similar enough.

## Configuration & tuning

A few constants are exposed for tuning recognition accuracy to your camera and lighting conditions:

| Setting | Location | Default | Effect |
|---|---|---|---|
| `scoreThreshold` | `FaceDetectionService` constructor | `0.6` | Minimum detector confidence for a face to be reported at all. Lower it if faces aren't being detected; raise it to reject false positives. |
| `nmsThreshold` | `FaceDetectionService` constructor | `0.3` | Controls how aggressively overlapping detections are merged. |
| `DefaultCosineThreshold` | `FaceMatcher.DefaultCosineThreshold` | `0.363` | Minimum similarity score for a match to be accepted rather than reported as `Unknown`. Raise it to reduce false matches; lower it if enrolled people aren't being recognized. |

## Testing

```bash
dotnet test tests/FacialRecognitionSystem.Tests/FacialRecognitionSystem.Tests.csproj
```

The test suite covers `FaceDatabase` (add/remove/persist/reload) and `FaceMatcher` (best-match selection and threshold behavior) with no dependency on a real camera or ONNX runtime, so it runs anywhere the .NET SDK is installed.

## Troubleshooting

- **No camera detected / black preview** — confirm another application isn't already holding the webcam, and that Windows camera privacy permissions allow desktop apps to access it.
- **"No face detected" on enroll** — make sure your face is well-lit and fully in frame; try lowering `scoreThreshold` in `FaceDetectionService`.
- **"Multiple faces detected" on enroll** — only one face may be in frame when enrolling; step out of frame anyone else who's visible.
- **Enrolled person shown as "Unknown"** — try lowering `FaceMatcher.DefaultCosineThreshold` slightly, or re-enroll under more consistent lighting.

## Tech stack

- [Emgu.CV](https://www.emgu.com/) — .NET binding for OpenCV (camera capture, image processing, ONNX inference)
- [opencv_zoo](https://github.com/opencv/opencv_zoo) — pretrained YuNet (detection) and SFace (recognition) ONNX models, Apache 2.0 licensed
- [CommunityToolkit.Mvvm](https://github.com/CommunityToolkit/dotnet) — MVVM source generators (`ObservableProperty`, `RelayCommand`)
- [xUnit](https://xunit.net/) — unit testing
- WPF on .NET 9

## License

This project's source code is provided as-is for personal and educational use. The bundled ONNX models under `models/` are sourced from [opencv_zoo](https://github.com/opencv/opencv_zoo) and are licensed under Apache 2.0.

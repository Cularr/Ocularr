interface ChapterSearchPayload {
  workId: number;
}

interface VolumeSearchPayload {
  seriesId: number;
  volumeWorkId: number;
}

type InteractiveSearchPayload = ChapterSearchPayload | VolumeSearchPayload;

export default InteractiveSearchPayload;

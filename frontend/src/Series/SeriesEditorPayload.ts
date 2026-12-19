export default interface SeriesEditorPayload {
  monitored?: boolean;
  qualityProfileId?: number;
  editionProfileId?: number;
  volumeFolder?: boolean;
  editionFolder?: boolean;
  rootFolderPath?: string;
}

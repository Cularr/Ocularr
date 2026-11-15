import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';

export interface OrganizePreviewModel extends ModelBase {
  seriesId: number;
  volumeNumber: number;
  chapterNumbers: number[];
  workFileId: number;
  existingPath: string;
  newPath: string;
}

const DEFAULT_ORGANIZE_PREVIEW: OrganizePreviewModel[] = [];

const useOrganizePreview = (
  seriesId: number,
  volumeWorkId?: number,
  volumeNumber?: number
) => {
  const queryParams: {
    seriesId: number;
    volumeWorkId?: number;
    volumeNumber?: number;
  } = { seriesId };

  if (volumeWorkId != null) {
    queryParams.volumeWorkId = volumeWorkId;
  }

  if (volumeNumber != null) {
    queryParams.volumeNumber = volumeNumber;
  }

  const { data, ...result } = useApiQuery<OrganizePreviewModel[]>({
    path: '/rename',
    queryParams,
  });

  return {
    items: data ?? DEFAULT_ORGANIZE_PREVIEW,
    ...result,
  };
};

export default useOrganizePreview;

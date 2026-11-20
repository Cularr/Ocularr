import ModelBase from 'App/ModelBase';
import useApiQuery from 'Helpers/Hooks/useApiQuery';

export interface RetagChange {
  field: string;
  oldValue?: string;
  newValue?: string;
}

export interface RetagPreviewModel extends ModelBase {
  seriesId: number;
  volumeNumber?: number;
  chapterNumbers: number[];
  workFileId: number;
  path: string;
  changes: RetagChange[];
}

export interface RetagPreviewFilter {
  volumeWorkId?: number;
  volumeNumber?: number;
  workFileId?: number;
}

const DEFAULT_RETAG_PREVIEW: RetagPreviewModel[] = [];

const useRetagPreview = (seriesId: number, filter: RetagPreviewFilter) => {
  const { data, ...result } = useApiQuery<RetagPreviewModel[]>({
    path: '/retag',
    queryParams: { seriesId, ...filter },
  });

  return {
    items: data ?? DEFAULT_RETAG_PREVIEW,
    ...result,
  };
};

export default useRetagPreview;

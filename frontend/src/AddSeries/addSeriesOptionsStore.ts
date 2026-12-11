import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import Language from 'Language/Language';
import { usePreferredMetadataLanguage } from 'Language/useLanguages';
import { Order, SeriesMonitor } from 'Series/Series';

export interface AddSeriesOptions {
  rootFolderPath: string;
  language: Language | null;
  monitor: SeriesMonitor;
  qualityProfileId: number;
  ordering: Order;
  volumeFolder: boolean;
  editionFolder: boolean;
  searchForMissingChapters: boolean;
  searchForCutoffUnmetChapters: boolean;
  tags: number[];
}

const { useOptions, useOption, setOption } =
  createOptionsStore<AddSeriesOptions>('add_series_options', () => {
    return {
      rootFolderPath: '',
      language: null,
      monitor: 'all',
      qualityProfileId: 0,
      ordering: 'hierarchical',
      volumeFolder: false,
      editionFolder: false,
      searchForMissingChapters: false,
      searchForCutoffUnmetChapters: false,
      tags: [],
    };
  });

export const useAddSeriesOptions = useOptions;
export const useAddSeriesOption = useOption;
export const setAddSeriesOption = setOption;

export const useAddSeriesLanguage = () => {
  const language = useAddSeriesOption('language');
  const preferredLanguage = usePreferredMetadataLanguage();

  return language ?? preferredLanguage;
};

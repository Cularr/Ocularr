import { FilterBuilderTag } from 'Components/Filter/Builder/FilterBuilderRowValue';
import { SelectedFilterKey } from 'Components/Filter/Filter';
import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import InteractiveSearchPayload from './InteractiveSearchPayload';

export interface ReleaseOptions {
  workSelectedFilterKey: SelectedFilterKey;
  volumeSelectedFilterKey: SelectedFilterKey;
  rejectionFilterTags: FilterBuilderTag<string, string>[];
}

const { useOption, getOptions, getOption, setOptions, setOption } =
  createOptionsStore<ReleaseOptions>(
    'release_options',
    () => {
      return {
        workSelectedFilterKey: 'all',
        volumeSelectedFilterKey: 'volume-pack',
        rejectionFilterTags: [],
      };
    },
    {
      version: 1,
      migrate: (persistedState) => {
        const { columns: _columns, ...options } =
          persistedState as ReleaseOptions & { columns?: unknown };

        return options;
      },
    }
  );

export const getReleaseOptions = getOptions;
export const setReleaseOptions = setOptions;
export const useReleaseOption = useOption;
export const getReleaseOption = getOption;
export const setReleaseOption = setOption;

export const getSelectedFilterKeyOption = (payload: InteractiveSearchPayload) =>
  'seriesId' in payload
    ? ('volumeSelectedFilterKey' as const)
    : ('workSelectedFilterKey' as const);

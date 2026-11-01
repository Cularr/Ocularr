import { createOptionsStore } from 'Helpers/Hooks/useOptionsStore';
import { SortDirection } from 'Helpers/Props/sortDirections';

interface WorkSelectOptions {
  sortKey: string;
  sortDirection: SortDirection;
}

const { useOptions, useOption, setOptions, setOption, setSort } =
  createOptionsStore<WorkSelectOptions>('work_selection_options', () => {
    return {
      sortKey: 'chapterNumber',
      sortDirection: 'ascending',
    };
  });

export const useWorkSelectionOptions = useOptions;
export const setWorkSelectionOptions = setOptions;
export const useWorkSelectionOption = useOption;
export const setWorkSelectionOption = setOption;
export const setWorkSelectionSort = setSort;

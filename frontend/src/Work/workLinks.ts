import { QueryClient } from '@tanstack/react-query';
import Work from './Work';

export const isSameWorkLink = (item: Work, updatedItem: Work) =>
  item.id === updatedItem.id && item.seriesId === updatedItem.seriesId;

export const updateCalendarWork = (
  queryClient: QueryClient,
  updatedItem: Work
) => {
  queryClient.setQueriesData<Work[]>({ queryKey: ['/calendar'] }, (oldData) => {
    if (!oldData) {
      return oldData;
    }

    const shown = oldData.find((item) => item.id === updatedItem.id);

    if (!shown) {
      return [...oldData, updatedItem];
    }

    return isSameWorkLink(shown, updatedItem)
      ? oldData.map((item) => (item === shown ? updatedItem : item))
      : oldData;
  });
};

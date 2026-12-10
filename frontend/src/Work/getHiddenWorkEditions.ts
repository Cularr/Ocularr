import { getMonitoredHiddenEditionIds } from 'Series/Details/getHiddenEditions';
import Series from 'Series/Series';
import Work from './Work';

export type HiddenWork = Pick<
  Work,
  'id' | 'inEdition' | 'inMonitoredEdition' | 'monitored'
>;

export default function getHiddenWorkEditions(
  {
    collections,
    selectedCollectionId,
  }: Pick<Series, 'collections' | 'selectedCollectionId'>,
  works: HiddenWork[]
) {
  const hiddenIds = works
    .filter((w) => w.monitored && !w.inEdition && w.inMonitoredEdition)
    .map(({ id }) => id);

  if (!hiddenIds.length) {
    return [];
  }

  const hiddenEditionIds = getMonitoredHiddenEditionIds(
    collections,
    selectedCollectionId
  );
  const hiddenEditions = collections.filter(({ id }) =>
    hiddenEditionIds.includes(id)
  );
  const editionIds = new Set(
    hiddenIds.flatMap((workId) => {
      const direct = hiddenEditions.filter(({ workIds }) =>
        workIds.includes(workId)
      );

      return (direct.length ? direct : hiddenEditions).map(({ id }) => id);
    })
  );

  return hiddenEditions.filter(({ id }) => editionIds.has(id));
}

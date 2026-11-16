import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import { Collection, Order } from 'Series/Series';
import * as orders from 'Utilities/Series/orders';
import { getWorkTerm } from 'Work/workTerms';

function getCollectionOrder({ kind }: Collection): Order {
  if (kind === 'chapter') {
    return orders.SEQUENTIAL;
  }

  if (kind === 'magazine') {
    return orders.CHRONOLOGICAL;
  }

  return orders.HIERARCHICAL;
}

function getAxisName({ kind }: Collection, chapterTerm?: string) {
  return getWorkTerm(
    kind === 'unknown' ? 'volume' : kind,
    chapterTerm
  ).plural();
}

export function getEditionOrder(
  collections: Collection[],
  collectionId: number | undefined,
  ordering: Order
): Order {
  const collection = collections.find(({ id }) => id === collectionId);

  return collection ? getCollectionOrder(collection) : ordering;
}

function getEditionLabel(collection: Collection) {
  return [
    ...new Set(
      [
        collection.editionName,
        collection.format,
        collection.medium,
        collection.language,
      ].filter(Boolean)
    ),
  ].join(' - ');
}

export function getEditionName(collection: Collection, chapterTerm?: string) {
  return getEditionLabel(collection) || getAxisName(collection, chapterTerm);
}

export default function getEditionOptions(
  collections: Collection[],
  chapterTerm?: string
): EnhancedSelectInputValue<number>[] {
  return collections.map((collection) => {
    const axisName = getAxisName(collection, chapterTerm);
    const editionName = getEditionLabel(collection);

    return {
      key: collection.id,
      value: editionName || axisName,
      hint: editionName ? axisName : undefined,
    };
  });
}

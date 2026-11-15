import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import { Collection, Order } from 'Series/Series';
import * as orders from 'Utilities/Series/orders';
import translate from 'Utilities/String/translate';

function getCollectionOrder({ kind }: Collection): Order {
  if (kind === 'chapter') {
    return orders.SEQUENTIAL;
  }

  if (kind === 'magazine') {
    return orders.CHRONOLOGICAL;
  }

  return orders.HIERARCHICAL;
}

function getKindName({ kind }: Collection) {
  if (kind === 'chapter') {
    return translate('Chapters');
  }

  if (kind === 'magazine') {
    return translate('Magazines');
  }

  return translate('Volumes');
}

function getOrderName(order: Order) {
  if (order === orders.SEQUENTIAL) {
    return translate('Sequential');
  }

  if (order === orders.CHRONOLOGICAL) {
    return translate('Chronological');
  }

  return translate('Hierarchical');
}

export function getEditionOrder(
  collections: Collection[],
  collectionId: number | undefined,
  ordering: Order
): Order {
  const collection = collections.find(({ id }) => id === collectionId);

  return collection ? getCollectionOrder(collection) : ordering;
}

export default function getEditionOptions(
  collections: Collection[]
): EnhancedSelectInputValue<number>[] {
  return collections.map((collection) => {
    return {
      key: collection.id,
      value:
        [
          ...new Set(
            [
              collection.editionName,
              collection.format,
              collection.medium,
              collection.language,
            ].filter(Boolean)
          ),
        ].join(' - ') || getKindName(collection),
      hint: getOrderName(getCollectionOrder(collection)),
    };
  });
}

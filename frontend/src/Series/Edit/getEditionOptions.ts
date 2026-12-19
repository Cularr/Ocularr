import { EnhancedSelectInputValue } from 'Components/Form/Select/EnhancedSelectInput';
import { Collection } from 'Series/Series';
import getCollectionMediumLabel from 'Utilities/Series/getCollectionMediumLabel';
import { getWorkTerm } from 'Work/workTerms';

function getAxisName({ kind }: Collection, chapterTerm?: string) {
  return getWorkTerm(
    kind === 'unknown' ? 'volume' : kind,
    chapterTerm
  ).plural();
}

function getEditionLabel(collection: Collection) {
  return [
    ...new Set(
      [
        collection.editionName,
        getCollectionMediumLabel(collection.medium),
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

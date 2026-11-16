import Language, { DEFAULT_LANGUAGE } from 'Language/Language';
import Series, { PublisherType } from 'Series/Series';

export function getPublisherNames(
  { publishers = [] }: Pick<Series, 'publishers'>,
  type?: PublisherType
) {
  return [
    ...new Set(
      publishers
        .filter((publisher) => !type || publisher.type === type)
        .map(({ name }) => name)
    ),
  ];
}

function getPublisher(series: Pick<Series, 'publishers'>, language?: Language) {
  const [englishPublisher] = getPublisherNames(series, 'english');

  if (language?.id === DEFAULT_LANGUAGE.id && englishPublisher) {
    return englishPublisher;
  }

  return getPublisherNames(series, 'original')[0];
}

export default getPublisher;

import Language, { DEFAULT_LANGUAGE } from 'Language/Language';
import Series from 'Series/Series';

function getPublisher(
  { originalPublisher, englishPublisher }: Series,
  language?: Language
) {
  if (language?.id === DEFAULT_LANGUAGE.id && englishPublisher) {
    return englishPublisher;
  }

  return originalPublisher;
}

export default getPublisher;

import { getEditionName } from 'Series/Edit/getEditionOptions';
import { Collection } from 'Series/Series';
import translate from 'Utilities/String/translate';

export default function getHiddenEditionTooltip(
  editions: Collection[],
  chapterTerm?: string
) {
  return translate('HiddenEditionTooltip', {
    editions: editions
      .map((edition) => getEditionName(edition, chapterTerm))
      .join(', '),
  });
}

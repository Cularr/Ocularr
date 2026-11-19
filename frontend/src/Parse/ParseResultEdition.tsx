import React from 'react';
import FieldSet from 'Components/FieldSet';
import translate from 'Utilities/String/translate';
import { ParsedWorkInfo } from './ParseModel';
import ParseResultItem from './ParseResultItem';
import styles from './ParseResult.module.css';

interface ParseResultEditionProps {
  parsedWorkInfo: ParsedWorkInfo;
}

function getTranslationTypeName(
  translationType: ParsedWorkInfo['translationType']
) {
  switch (translationType) {
    case 'fan':
      return translate('FanTranslation');
    case 'machine':
      return translate('MachineTranslation');
    default:
      return '-';
  }
}

function ParseResultEdition({ parsedWorkInfo }: ParseResultEditionProps) {
  const {
    coloredEdition,
    translationType,
    upscaled,
    webtoon,
    coverToCover,
    collectedEdition,
  } = parsedWorkInfo;

  return (
    <FieldSet legend={translate('Edition')}>
      <div className={styles.container}>
        <div className={styles.column}>
          <ParseResultItem
            title={translate('Color')}
            data={coloredEdition ? translate('FullColor') : '-'}
          />

          <ParseResultItem
            title={translate('TranslationType')}
            data={getTranslationTypeName(translationType)}
          />

          <ParseResultItem
            title={translate('CollectedEdition')}
            data={collectedEdition ? translate('True') : '-'}
          />
        </div>

        <div className={styles.column}>
          <ParseResultItem
            title={translate('Upscaled')}
            data={upscaled ? translate('True') : '-'}
          />

          <ParseResultItem
            title={translate('Webtoon')}
            data={webtoon ? translate('True') : '-'}
          />

          <ParseResultItem
            title={translate('CoverToCover')}
            data={coverToCover ? translate('True') : '-'}
          />
        </div>
      </div>
    </FieldSet>
  );
}

export default ParseResultEdition;

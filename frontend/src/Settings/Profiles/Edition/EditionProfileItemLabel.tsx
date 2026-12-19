import React from 'react';
import Label from 'Components/Label';
import Tooltip from 'Components/Tooltip/Tooltip';
import { kinds, tooltipPositions } from 'Helpers/Props';
import { useFilteredLanguages } from 'Language/useLanguages';
import translate from 'Utilities/String/translate';
import {
  getItemName,
  getMonitorName,
  getValueName,
} from './editionProfileItemNames';
import { EditionProfileItemModel } from './useEditionProfiles';
import styles from './EditionProfile.module.css';

function EditionProfileItemLabel({
  type,
  allowed,
  monitor,
  values,
}: EditionProfileItemModel) {
  const { data: languages } = useFilteredLanguages();

  if (!allowed) {
    return null;
  }

  if (type === 'mostVolumes') {
    return <Label outline={true}>{getItemName(type)}</Label>;
  }

  const title = `${getItemName(type)}: ${getMonitorName(monitor)}`;
  const names = values.map((value) =>
    type === 'edition' && value !== 'others'
      ? value
      : getValueName(value, languages)
  );

  if (names.length < 2) {
    return (
      <Label className={styles.groupChip} outline={true} title={title}>
        <span className={styles.groupName}>{names[0] ?? translate('Any')}</span>
      </Label>
    );
  }

  return (
    <Tooltip
      className={styles.groupReference}
      anchor={
        <Label className={styles.groupChip} outline={true} title={title}>
          <span className={styles.groupName}>{names[0]}</span>

          <span className={styles.groupCount}>+{names.length - 1}</span>
        </Label>
      }
      tooltip={
        <div>
          {names.map((name) => (
            <Label key={name} kind={kinds.DEFAULT}>
              {name}
            </Label>
          ))}
        </div>
      }
      kind={kinds.INVERSE}
      position={tooltipPositions.TOP}
    />
  );
}

export default EditionProfileItemLabel;

import React, { useCallback } from 'react';
import Icon from 'Components/Icon';
import Link from 'Components/Link/Link';
import { icons } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import styles from './SelectEditionRow.module.css';

interface SelectEditionRowProps {
  editionId: number;
  name: string;
  isSelected: boolean;
  workFileIds: number[];
  listedFileNames: string[];
  isExistingFile: boolean;
  onEditionSelect(editionId: number): unknown;
}

function SelectEditionRow({
  editionId,
  name,
  isSelected,
  workFileIds,
  listedFileNames,
  isExistingFile,
  onEditionSelect,
}: SelectEditionRowProps) {
  const handlePress = useCallback(() => {
    onEditionSelect(editionId);
  }, [editionId, onEditionSelect]);

  const fileName = listedFileNames
    .map((relativePath) => relativePath.split(/[\\/]/).pop())
    .join(', ');

  return (
    <Link
      className={styles.edition}
      component="div"
      isDisabled={isExistingFile && !isSelected && workFileIds.length > 0}
      onPress={handlePress}
    >
      <Icon
        className={styles.selectIcon}
        name={isSelected ? icons.CHECK_SQUARE : icons.SQUARE}
      />

      <div className={styles.text}>
        <span>{name}</span>

        {fileName && !isSelected && isExistingFile ? (
          <span className={styles.file}>
            {translate('SwapWithFile', { fileName })}
          </span>
        ) : null}
      </div>
    </Link>
  );
}

export default SelectEditionRow;

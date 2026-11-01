import React, { useCallback } from 'react';
import { useSelect } from 'App/Select/SelectContext';
import TableRowCell from 'Components/Table/Cells/TableRowCell';
import TableSelectCell from 'Components/Table/Cells/TableSelectCell';
import TableRowButton from 'Components/Table/TableRowButton';
import { icons, kinds } from 'Helpers/Props';
import { SelectStateInputProps } from 'typings/props';
import padNumber from 'Utilities/Number/padNumber';
import translate from 'Utilities/String/translate';
import Work from 'Work/Work';
import Icon from '../../Components/Icon';
import styles from './SelectWorkRow.module.css';

function getWarningMessage(
  unverifiedSceneNumbering: boolean,
  isSequential: boolean,
  absoluteChapterNumber: number | undefined
) {
  const messages = [];

  if (unverifiedSceneNumbering) {
    messages.push(translate('SceneNumberNotVerified'));
  }

  if (isSequential && !absoluteChapterNumber) {
    messages.push(translate('EpisodeMissingAbsoluteNumber'));
  }

  return messages.join('\n');
}

interface SelectWorkRowProps {
  id: number;
  volumeNumber?: number;
  chapterNumber: number;
  absoluteChapterNumber: number | undefined;
  title: string;
  releaseDate: string;
  isSequential: boolean;
  isSelected?: boolean;
  unverifiedSceneNumbering?: boolean;
}

function SelectWorkRow({
  id,
  volumeNumber,
  chapterNumber,
  absoluteChapterNumber,
  title,
  releaseDate,
  isSequential,
  unverifiedSceneNumbering = false,
}: SelectWorkRowProps) {
  const { toggleSelected, useIsSelected } = useSelect<Work>();
  const isSelected = useIsSelected(id);

  const handleSelectedChange = useCallback(
    ({ id, value, shiftKey = false }: SelectStateInputProps) => {
      toggleSelected({
        id,
        isSelected: value,
        shiftKey,
      });
    },
    [toggleSelected]
  );

  const handlePress = useCallback(() => {
    handleSelectedChange({ id, value: !isSelected, shiftKey: false });
  }, [id, isSelected, handleSelectedChange]);

  const warningMessage = getWarningMessage(
    unverifiedSceneNumbering,
    isSequential,
    absoluteChapterNumber
  );

  return (
    <TableRowButton onPress={handlePress}>
      <TableSelectCell
        id={id}
        isSelected={isSelected}
        onSelectedChange={handleSelectedChange}
      />

      <TableRowCell>
        {volumeNumber === undefined
          ? chapterNumber
          : `${volumeNumber}x${padNumber(chapterNumber, 2)}`}
        {isSequential && !!absoluteChapterNumber
          ? ` (${absoluteChapterNumber})`
          : ''}
        {warningMessage ? (
          <Icon
            className={styles.warning}
            name={icons.WARNING}
            kind={kinds.WARNING}
            title={warningMessage}
          />
        ) : null}
      </TableRowCell>

      <TableRowCell>{title}</TableRowCell>

      <TableRowCell>{releaseDate}</TableRowCell>
    </TableRowButton>
  );
}

export default SelectWorkRow;

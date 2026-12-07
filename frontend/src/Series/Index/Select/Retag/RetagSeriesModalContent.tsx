import React, { useCallback } from 'react';
import CommandNames from 'Commands/CommandNames';
import { useExecuteCommand } from 'Commands/useCommands';
import Button from 'Components/Link/Button';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { kinds } from 'Helpers/Props';
import translate from 'Utilities/String/translate';
import useSelectedSeriesTitles from '../useSelectedSeriesTitles';
import styles from '../Organize/OrganizeSeriesModalContent.module.css';

export interface RetagSeriesModalContentProps {
  onModalClose: () => void;
}

function RetagSeriesModalContent({
  onModalClose,
}: RetagSeriesModalContentProps) {
  const executeCommand = useExecuteCommand();
  const { seriesIds, seriesTitles } = useSelectedSeriesTitles();

  const onRetagPress = useCallback(() => {
    executeCommand({
      name: CommandNames.RetagSeries,
      seriesIds,
    });

    onModalClose();
  }, [seriesIds, onModalClose, executeCommand]);

  return (
    <ModalContent onModalClose={onModalClose}>
      <ModalHeader>{translate('RetagSelectedSeriesModalHeader')}</ModalHeader>

      <ModalBody>
        <div className={styles.message}>
          {translate('RetagSelectedSeriesModalConfirmation', {
            count: seriesTitles.length,
          })}
        </div>

        <ul>
          {seriesTitles.map(({ id, title }) => {
            return <li key={id}>{title}</li>;
          })}
        </ul>
      </ModalBody>

      <ModalFooter>
        <Button onPress={onModalClose}>{translate('Cancel')}</Button>

        <Button kind={kinds.DANGER} onPress={onRetagPress}>
          {translate('Retag')}
        </Button>
      </ModalFooter>
    </ModalContent>
  );
}

export default RetagSeriesModalContent;
